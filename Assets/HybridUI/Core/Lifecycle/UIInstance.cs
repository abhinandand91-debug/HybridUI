using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace HybridUI.Core
{
    // One logical UI instance (ADR-0004): open path, outcome latch and the single 12-step release path (ADR-0007).
    // Every state change goes through UITransitionTable. The first outcome wins; cleanup never changes it.
    internal sealed class UIInstance<TData, TResult> : UIInstanceBase, IUIOutcome<TResult>
    {
        private readonly UIInstanceId m_Id;
        private readonly UIDefinition m_Definition;
        private readonly ShowOptions m_Options;
        private readonly PresentationDecision m_Decision;
        private readonly IUIBackend m_Backend;
        private readonly UIRuntime m_Runtime;
        private readonly UIScope m_OwnerScope;
        private readonly UIScope m_Children;
        private readonly Func<IUIController<TData, TResult>> m_ControllerFactory;
        private readonly Func<IUIView> m_CreateView;
        private readonly TData m_Data;
        private readonly CancellationToken m_CallerLifetime;
        private readonly CancellationTokenSource m_Lifetime = new CancellationTokenSource();
        private readonly TaskCompletionSource<bool> m_Presented = new TaskCompletionSource<bool>();
        private readonly TaskCompletionSource<UIResult<TResult>> m_Result = new TaskCompletionSource<UIResult<TResult>>();

        private CancellationTokenRegistration m_CallerRegistration;
        private CancellationTokenSource m_ShowTransition;
        private CancellationTokenSource m_HideTransition;
        private IUIControllerHooks<TData, TResult> m_Controller;
        private UIContext m_Context;
        private IUIView m_View;
        private IUITickable m_Tickable;
        private IHybridUI m_ChildUI;
        private UIState m_State = UIState.Created;

        // Progress: a closing step runs only if the matching opening step started.
        private bool m_InScope;
        private bool m_CreatedStarted;
        private bool m_ViewLeased;
        private bool m_AttachStarted;
        private bool m_LayerCounted;
        private bool m_BindStarted;
        private bool m_BindCompleted;
        private bool m_BoundStarted;
        private bool m_BoundCompleted;
        private bool m_RootsShown;
        private bool m_ShowingStarted;
        private bool m_VisibleStarted;
        private bool m_Interactable;
        private bool m_ViewLost;
        private bool m_IsOpening;
        private bool m_IsNavigating;
        private bool m_ReleaseStarted;
        private bool m_Snap;
        private bool m_LifetimeDisposed;

        // Latched outcome.
        private bool m_HasOutcome;
        private UIResultStatus m_Status;
        private TResult m_Value;
        private Exception m_PrimaryException;
        private List<Exception> m_CleanupErrors;

        public UIInstance(
            UIInstanceId id,
            UIDefinition definition,
            ShowOptions options,
            PresentationDecision decision,
            IUIBackend backend,
            UIRuntime runtime,
            UIScope ownerScope,
            Func<IUIController<TData, TResult>> controllerFactory,
            Func<IUIView> createView,
            TData data,
            CancellationToken lifetime)
        {
            m_Id = id;
            m_Definition = definition;
            m_Options = options;
            m_Decision = decision;
            m_Backend = backend;
            m_Runtime = runtime;
            m_OwnerScope = ownerScope;
            m_Children = new UIScope(UIScopeId.ForInstance(id), ownerScope.Directory);
            m_ControllerFactory = controllerFactory;
            m_CreateView = createView;
            m_Data = data;
            m_CallerLifetime = lifetime;
            Handle = new UIHandle<TResult>(this);
        }

        public override UIInstanceId Id
        {
            get
            {
                return m_Id;
            }
        }

        public override UIState State
        {
            get
            {
                return m_State;
            }
        }

        public override UICategory Category
        {
            get
            {
                return m_Definition.Category;
            }
        }

        public UIHandle<TResult> Handle { get; }

        // The scope that owns UI opened through this instance's context.
        public UIScope Children
        {
            get
            {
                return m_Children;
            }
        }

        public override Task Completion
        {
            get
            {
                return m_Result.Task;
            }
        }

        public override Task Presented
        {
            get
            {
                return m_Presented.Task;
            }
        }

        public Task<UIResult<TResult>> Result
        {
            get
            {
                return m_Result.Task;
            }
        }

        // True once release has finished and the lifetime token source is disposed.
        internal bool IsLifetimeDisposed
        {
            get
            {
                return m_LifetimeDisposed;
            }
        }

        public IHybridUI UI
        {
            get
            {
                if (m_Runtime.Service == null)
                {
                    throw new InvalidOperationException("This instance runs without a HybridUIRoot; UIContext.UI is unavailable.");
                }

                if (m_ChildUI == null)
                {
                    m_ChildUI = m_Runtime.Service.ForScope(m_Children);
                }

                return m_ChildUI;
            }
        }

        // Runs synchronously until the first asynchronous step.
        public UIHandle<TResult> Start()
        {
            if (m_IsOpening || m_ReleaseStarted)
            {
                throw new InvalidOperationException("A UI instance can be started only once.");
            }

            m_IsOpening = true;
            UITasks.Forget(OpenAsync(), "open of '" + m_Definition.Id + "' " + m_Id);
            return Handle;
        }

        public bool TryComplete(TResult value)
        {
            return RequestClose(UIResultStatus.Completed, value, null, false);
        }

        public override bool TryDismiss()
        {
            return RequestClose(UIResultStatus.Dismissed, default, null, false);
        }

        // Closure by a parent, scope, scene unload or root teardown: no transitions (ADR-0007).
        public override bool TryCloseByOwner()
        {
            return RequestClose(UIResultStatus.ClosedByOwner, default, null, true);
        }

        public DecisionReport Explain()
        {
            if (m_Runtime.Service == null)
            {
                throw new InvalidOperationException("This instance runs without a HybridUIRoot; Explain is unavailable.");
            }

            return m_Runtime.Service.Explain(m_Definition, m_Options);
        }

        // Called by a backend when the view was destroyed outside the framework (ADR-0007): steps 7–9 are skipped.
        public void OnViewLost()
        {
            if (!m_ViewLeased || m_ViewLost || m_State == UIState.Destroyed)
            {
                return;
            }

            m_ViewLost = true;
            Debug.LogWarning("HybridUI '" + m_Definition.Id + "' " + Id + ": its view was destroyed outside HybridUI; closing.");
            TryCloseByOwner();
        }

        public override async Task HideIntoHistoryAsync()
        {
            // Pushed over from its own OnVisible: the open is still running, so hide once it has ended.
            if (m_IsOpening)
            {
                await m_Presented.Task;
            }

            if (m_State != UIState.Visible || !CanNavigate())
            {
                return;
            }

            m_IsNavigating = true;
            try
            {
                await RunHistoryHideAsync();
            }
            catch (Exception error)
            {
                OnUnexpectedError(error, "hide into history");
            }

            await FinishNavigationAsync();
        }

        public override async Task ShowFromHistoryAsync()
        {
            if (m_State != UIState.Hidden || !CanNavigate())
            {
                return;
            }

            m_IsNavigating = true;
            try
            {
                await RunShowStepsAsync();
            }
            catch (Exception error)
            {
                OnUnexpectedError(error, "show from history");
            }

            await FinishNavigationAsync();
        }

        // A throwing OnBackRequested is logged and counts as a refusal; the UI stays open.
        public override bool RequestBack()
        {
            if (m_State != UIState.Visible || !CanNavigate())
            {
                return false;
            }

            bool accepted;
            try
            {
                accepted = m_Controller.RaiseBackRequested();
            }
            catch (Exception error)
            {
                Debug.LogError("HybridUI '" + m_Definition.Id + "' " + Id + ": OnBackRequested threw; the back request is refused: " + error);
                return false;
            }

            return accepted && TryDismiss();
        }

        private bool CanNavigate()
        {
            return !m_HasOutcome && !m_IsOpening && !m_IsNavigating && !m_ReleaseStarted;
        }

        // Always reaches Hidden, even if a step throws (that latches Failed), so the release path never hides twice.
        private async Task RunHistoryHideAsync()
        {
            Guard(StopTickingAndInput, "stop ticking and input");
            TransitionTo(UIState.Hiding);
            UncountFromLayer();
            TryOpenStep(m_Controller.RaiseHiding);
            if (!m_ViewLost)
            {
                await PlayHistoryHideAsync();
                DetectDestroyedView();
            }

            if (m_RootsShown && !m_ViewLost)
            {
                TryOpenStep(HideRoots);
            }

            m_RootsShown = false;
            TransitionTo(UIState.Hidden);
            m_ShowingStarted = false;
            if (m_VisibleStarted)
            {
                m_VisibleStarted = false;
                TryOpenStep(m_Controller.RaiseHidden);
            }
        }

        private async Task PlayHistoryHideAsync()
        {
            m_HideTransition = new CancellationTokenSource();
            if (m_Snap)
            {
                m_HideTransition.Cancel();
            }

            try
            {
                await m_Backend.Transitions.PlayAsync(m_View, m_Decision.Transition.Value, UITransitionDirection.Hide, m_HideTransition.Token);
            }
            catch (OperationCanceledException)
            {
                // Snapped by an owner close.
            }
            catch (Exception error)
            {
                Fail(error);
            }
            finally
            {
                CancellationTokenSource hideTransition = m_HideTransition;
                m_HideTransition = null;
                hideTransition.Dispose();
            }
        }

        // An outcome latched during a navigation step is released once the step has ended.
        private async Task FinishNavigationAsync()
        {
            m_IsNavigating = false;
            if (m_HasOutcome)
            {
                await ReleaseAsync();
            }
        }

        // ADR-0007 "next lifecycle call" detection: a Unity view destroyed outside HybridUI compares equal to null.
        private void DetectDestroyedView()
        {
            if (!m_ViewLeased || m_ViewLost)
            {
                return;
            }

            UnityEngine.Object unityView = m_View as UnityEngine.Object;
            if (!ReferenceEquals(unityView, null) && unityView == null)
            {
                m_ViewLost = true;
                if (!IsRootShuttingDown())
                {
                    Debug.LogWarning("HybridUI '" + m_Definition.Id + "' " + Id + ": its view was destroyed outside HybridUI.");
                }
            }
        }

        // Top level of the open path: an exception that escaped every step guard still ends in the release path, so
        // Result always completes.
        private async Task OpenAsync()
        {
            try
            {
                await RunOpenAsync();
            }
            catch (Exception error)
            {
                OnUnexpectedError(error, "open");
            }

            m_IsOpening = false;
            if (m_HasOutcome)
            {
                await ReleaseAsync();
                return;
            }

            m_Presented.TrySetResult(true);
        }

        private async Task RunOpenAsync()
        {
            if (m_OwnerScope.IsClosed)
            {
                RequestClose(UIResultStatus.ClosedByOwner, default, null, true);
            }
            else if (m_CallerLifetime.IsCancellationRequested)
            {
                RequestClose(UIResultStatus.Cancelled, default, null, true);
            }
            else
            {
                m_OwnerScope.Add(this);
                m_InScope = true;
                m_CallerRegistration = m_CallerLifetime.Register(OnCallerCancelled, true);
                await RunOpenStepsAsync();
            }
        }

        private async Task RunOpenStepsAsync()
        {
            if (!TryOpenStep(CreateController) || !TryOpenStep(RaiseCreated))
            {
                return;
            }

            TransitionTo(UIState.Loading);
            if (!await TryLeaseViewAsync())
            {
                return;
            }

            if (!TryOpenStep(AttachView) || !TryOpenStep(BindView) || !TryOpenStep(RaiseBound))
            {
                return;
            }

            await RunShowStepsAsync();
        }

        // Showing → Visible: used by the open path and by ShowFromHistoryAsync.
        private async Task RunShowStepsAsync()
        {
            TransitionTo(UIState.Showing);
            if (!TryOpenStep(ShowRoots) || !TryOpenStep(RaiseShowing) || !await TryPlayShowTransitionAsync())
            {
                return;
            }

            TransitionTo(UIState.Visible);
            if (!TryOpenStep(EnableInput))
            {
                return;
            }

            StartTicking();
            TryOpenStep(RaiseVisible);
        }

        private void CreateController()
        {
            IUIController<TData, TResult> controller = m_ControllerFactory();
            m_Controller = controller as IUIControllerHooks<TData, TResult>;
            if (m_Controller == null)
            {
                string typeName = controller == null ? "null" : controller.GetType().FullName;
                throw new InvalidOperationException("Controller factory for '" + m_Definition.Id + "' returned " + typeName + "; controllers must derive from UIController<TView, TData, TResult>.");
            }

            m_Context = new UIContext(this, m_Lifetime.Token);
            m_Controller.Initialize(m_Data, m_Context, this);
            m_Tickable = controller as IUITickable;
        }

        private void RaiseCreated()
        {
            m_CreatedStarted = true;
            m_Controller.RaiseCreated();
        }

        private async Task<bool> TryLeaseViewAsync()
        {
            try
            {
                IUIView view = await m_Backend.Views.LeaseAsync(m_Definition, m_CreateView, m_Lifetime.Token);
                if (view == null)
                {
                    throw new InvalidOperationException("View factory returned no view for '" + m_Definition.Id + "'.");
                }

                m_View = view;
                m_ViewLeased = true;
            }
            catch (OperationCanceledException) when (m_HasOutcome)
            {
                return false;
            }
            catch (Exception error)
            {
                Fail(error);
                return false;
            }

            return !m_HasOutcome;
        }

        private void AttachView()
        {
            m_AttachStarted = true;
            m_Backend.LayerHost.Attach(m_View, m_Decision.Layer.Value, m_Decision.RenderOrder);
        }

        private void BindView()
        {
            if (!m_Controller.TrySetView(m_View))
            {
                throw new InvalidOperationException("View " + m_View.GetType().FullName + " does not match the controller of '" + m_Definition.Id + "'.");
            }

            m_BindStarted = true;
            m_View.Bind();
            m_BindCompleted = true;
        }

        private void RaiseBound()
        {
            m_BoundStarted = true;
            m_Controller.RaiseBound();
            m_BoundCompleted = true;
        }

        private void ShowRoots()
        {
            m_RootsShown = true;
            CountInLayer();
            SetRootsVisible(true);
        }

        // Same-layer warning (LayerBackendMonitor): counts from the show until a hide starts or an outcome latches.
        private void CountInLayer()
        {
            if (!m_LayerCounted)
            {
                m_LayerCounted = true;
                m_Runtime.Layers.Shown(m_Decision.Layer.Value, m_Backend.Kind);
            }
        }

        private void UncountFromLayer()
        {
            if (m_LayerCounted)
            {
                m_LayerCounted = false;
                m_Runtime.Layers.Hidden(m_Decision.Layer.Value, m_Backend.Kind);
            }
        }

        private void RaiseShowing()
        {
            m_ShowingStarted = true;
            m_Controller.RaiseShowing();
        }

        private async Task<bool> TryPlayShowTransitionAsync()
        {
            m_ShowTransition = new CancellationTokenSource();
            try
            {
                await m_Backend.Transitions.PlayAsync(m_View, m_Decision.Transition.Value, UITransitionDirection.Show, m_ShowTransition.Token);
            }
            catch (OperationCanceledException) when (m_HasOutcome)
            {
                // Snapped by a close request.
            }
            catch (Exception error)
            {
                Fail(error);
            }
            finally
            {
                CancellationTokenSource showTransition = m_ShowTransition;
                m_ShowTransition = null;
                showTransition.Dispose();
            }

            return !m_HasOutcome;
        }

        private void EnableInput()
        {
            m_Interactable = true;
            SetRootsInteractable(true);
        }

        private void RaiseVisible()
        {
            m_VisibleStarted = true;
            m_Controller.RaiseVisible();
        }

        private void StartTicking()
        {
            if (m_Tickable != null)
            {
                m_Runtime.Ticks.Register(m_Tickable);
            }
        }

        // Runs one open step; a throw becomes the Failed outcome. False when opening must stop.
        private bool TryOpenStep(Action step)
        {
            try
            {
                step();
            }
            catch (Exception error)
            {
                Fail(error);
            }

            return !m_HasOutcome;
        }

        // During root teardown, views destroyed together with the root GameObject are expected, not a warning.
        private bool IsRootShuttingDown()
        {
            return m_Runtime.Service != null && m_Runtime.Service.IsShuttingDown;
        }

        private void OnCallerCancelled()
        {
            RequestClose(UIResultStatus.Cancelled, default, null, false);
        }

        private void Fail(Exception error)
        {
            if (RequestClose(UIResultStatus.Failed, default, error, true))
            {
                Debug.LogError("HybridUI '" + m_Definition.Id + "' " + Id + " failed: " + error);
            }
        }

        // An exception no step guard caught. Before an outcome it becomes Failed; after one, it joins the cleanup
        // errors so the latched outcome stays.
        private void OnUnexpectedError(Exception error, string stage)
        {
            if (RequestClose(UIResultStatus.Failed, default, error, true))
            {
                Debug.LogError("HybridUI '" + m_Definition.Id + "' " + Id + " failed unexpectedly during " + stage + ": " + error);
                return;
            }

            AddCleanupError(error, stage + " (unexpected)");
        }

        // ADR-0007 step 1: the first accepted outcome is latched; later requests return false.
        private bool RequestClose(UIResultStatus status, TResult value, Exception error, bool snap)
        {
            if (m_HasOutcome)
            {
                if (snap)
                {
                    SnapRunningHide();
                }

                return false;
            }

            m_HasOutcome = true;
            m_Status = status;
            m_Value = value;
            m_PrimaryException = error;

            // A close while the show transition runs snaps it, and the hide transition (ADR-0003).
            CancellationTokenSource showTransition = m_ShowTransition;
            m_Snap = snap || showTransition != null;
            Guard(CancelLifetime, "cancel lifetime token");
            if (showTransition != null)
            {
                Guard(showTransition.Cancel, "snap show transition");
            }

            if (snap)
            {
                SnapRunningHide();
            }

            // Leaving: a screen shown again below it (pop) must not count both at once.
            UncountFromLayer();
            Action<UIInstanceBase, UIResultStatus> latched = OutcomeLatched;
            if (latched != null)
            {
                Guard(() => latched(this, status), "navigation update");
            }

            if (!m_IsOpening && !m_IsNavigating && !m_ReleaseStarted)
            {
                UITasks.Forget(ReleaseAsync(), "release of '" + m_Definition.Id + "' " + m_Id);
            }

            return true;
        }

        // An owner close (parent, scope, scene or root teardown) during the hide transition snaps it; the latched
        // outcome stays. Without this, a root destroyed mid-fade would leave the release waiting on a transition
        // that nothing advances any more.
        private void SnapRunningHide()
        {
            CancellationTokenSource hideTransition = m_HideTransition;
            if (hideTransition == null || hideTransition.IsCancellationRequested)
            {
                return;
            }

            m_Snap = true;
            Guard(hideTransition.Cancel, "snap hide transition");
        }

        private void CancelLifetime()
        {
            m_Lifetime.Cancel();
        }

        // ADR-0007 steps 2–12. Each step runs only if what it undoes was reached, and is guarded on its own. An
        // exception that escapes steps 2–8 skips to steps 9–12 with the view treated as inconsistent; Result always
        // completes and the lifetime token source is always disposed.
        private async Task ReleaseAsync()
        {
            if (m_ReleaseStarted)
            {
                return;
            }

            m_ReleaseStarted = true;
            try
            {
                bool consistent = false;
                try
                {
                    consistent = await ReleaseUntilDetachedAsync();
                }
                catch (Exception error)
                {
                    AddCleanupError(error, "release (unexpected)");
                }

                FinishRelease(consistent);
            }
            catch (Exception error)
            {
                AddCleanupError(error, "finish release (unexpected)");
            }
            finally
            {
                CompleteRelease();
            }
        }

        // Steps 2–8. False if the view is inconsistent and must not be pooled.
        private async Task<bool> ReleaseUntilDetachedAsync()
        {
            m_CallerRegistration.Dispose();
            DetectDestroyedView();
            Guard(StopTickingAndInput, "stop ticking and input");
            await ReleaseChildrenAsync();
            DetectDestroyedView();
            if (m_ShowingStarted)
            {
                await HideAsync();
            }

            return ReleaseBinding();
        }

        // Steps 9–12.
        private void FinishRelease(bool consistent)
        {
            ReturnView(consistent);
            if (m_CreatedStarted)
            {
                Guard(m_Controller.RaiseDestroyed, "OnDestroyed");
            }

            Guard(DisposeLifetimeSubscriptions, "lifetime subscriptions");
            TransitionTo(UIState.Destroyed);
            Guard(LeaveScope, "leave scope");
        }

        // Runs even when steps 9–12 were cut short: Destroyed is reachable from every state.
        private void CompleteRelease()
        {
            try
            {
                if (m_State != UIState.Destroyed)
                {
                    TransitionTo(UIState.Destroyed);
                }

                Guard(LeaveScope, "leave scope");
            }
            finally
            {
                m_Lifetime.Dispose();
                m_LifetimeDisposed = true;
                m_Presented.TrySetResult(true);
                m_Result.TrySetResult(new UIResult<TResult>(m_Status, m_Value, m_PrimaryException, m_CleanupErrors));
            }
        }

        // Step 3: children newest first, ClosedByOwner, snapped. A child's cleanup errors stay in its own result.
        private async Task ReleaseChildrenAsync()
        {
            m_Children.Close();
            try
            {
                await m_Children.ReleaseAllAsync();
            }
            catch (Exception error)
            {
                AddCleanupError(error, "release children");
            }
        }

        // Steps 4 and 5.
        private async Task HideAsync()
        {
            TransitionTo(UIState.Hiding);
            UncountFromLayer();
            if (!Guard(m_Controller.RaiseHiding, "OnHiding"))
            {
                m_Snap = true;
            }

            if (!m_ViewLost)
            {
                await PlayHideTransitionAsync();
                DetectDestroyedView();
            }

            if (m_RootsShown && !m_ViewLost)
            {
                Guard(HideRoots, "hide roots");
            }

            TransitionTo(UIState.Hidden);
            if (m_VisibleStarted)
            {
                Guard(m_Controller.RaiseHidden, "OnHidden");
            }
        }

        private async Task PlayHideTransitionAsync()
        {
            m_HideTransition = new CancellationTokenSource();
            if (m_Snap)
            {
                m_HideTransition.Cancel();
            }

            try
            {
                await m_Backend.Transitions.PlayAsync(m_View, m_Decision.Transition.Value, UITransitionDirection.Hide, m_HideTransition.Token);
            }
            catch (OperationCanceledException)
            {
                // Snapped.
            }
            catch (Exception error)
            {
                AddCleanupError(error, "hide transition");
            }
            finally
            {
                CancellationTokenSource hideTransition = m_HideTransition;
                m_HideTransition = null;
                hideTransition.Dispose();
            }
        }

        // Steps 6–8. False if the view is inconsistent and must not be pooled.
        private bool ReleaseBinding()
        {
            bool consistent = true;
            if (m_BoundStarted)
            {
                consistent &= Guard(RaiseUnbinding, "OnUnbinding");
            }

            consistent &= Guard(DisposeVisibleSubscriptions, "visible subscriptions");
            if (m_ViewLost)
            {
                return false;
            }

            if (m_BindStarted)
            {
                consistent &= Guard(UnbindView, "view Unbind");
            }

            if (m_AttachStarted)
            {
                consistent &= Guard(DetachView, "detach");
            }

            return consistent;
        }

        // Step 9: pooled only if the policy allows, Bind and OnBound completed, and steps 6–8 succeeded.
        private void ReturnView(bool consistent)
        {
            if (!m_ViewLeased || m_ViewLost)
            {
                m_View = null;
                return;
            }

            bool keepForReuse = m_Decision.Pooling.Value == PoolingPolicy.CacheOne && m_BindCompleted && m_BoundCompleted && consistent;
            IUIView view = m_View;
            Guard(() => m_Backend.Views.Return(m_Definition, view, keepForReuse), "return view");
            m_View = null;
        }

        private void StopTickingAndInput()
        {
            if (m_Tickable != null)
            {
                m_Runtime.Ticks.Unregister(m_Tickable);
            }

            if (m_Interactable && !m_ViewLost)
            {
                m_Interactable = false;
                SetRootsInteractable(false);
            }
        }

        private void HideRoots()
        {
            SetRootsVisible(false);
        }

        private void RaiseUnbinding()
        {
            try
            {
                m_Controller.RaiseUnbinding();
            }
            finally
            {
                m_Controller.ClearView();
            }
        }

        private void DisposeVisibleSubscriptions()
        {
            if (m_Context != null)
            {
                m_Context.VisibleSubscriptions.DisposeAll();
            }
        }

        private void UnbindView()
        {
            m_View.Unbind();
        }

        // The layer host detaches; Core then removes the view's roots from every group (ADR-0005).
        private void DetachView()
        {
            try
            {
                m_Backend.LayerHost.Detach(m_View);
            }
            finally
            {
                m_Runtime.Groups.RemoveRoots(m_View.Roots);
                UncountFromLayer();
            }
        }

        private void DisposeLifetimeSubscriptions()
        {
            if (m_Context != null)
            {
                m_Context.LifetimeSubscriptions.DisposeAll();
            }
        }

        private void LeaveScope()
        {
            if (m_InScope)
            {
                m_InScope = false;
                m_OwnerScope.Remove(this);
            }
        }

        private void SetRootsVisible(bool visible)
        {
            IReadOnlyList<IRenderRoot> roots = m_View.Roots;
            for (int rootIndex = 0; rootIndex < roots.Count; rootIndex++)
            {
                roots[rootIndex].SetVisible(visible);
            }
        }

        private void SetRootsInteractable(bool interactable)
        {
            IReadOnlyList<IRenderRoot> roots = m_View.Roots;
            for (int rootIndex = 0; rootIndex < roots.Count; rootIndex++)
            {
                roots[rootIndex].SetInteractable(interactable);
            }
        }

        // Runs one cleanup step; a throw is logged and collected, never changing the outcome.
        private bool Guard(Action step, string stepName)
        {
            try
            {
                step();
                return true;
            }
            catch (Exception error)
            {
                AddCleanupError(error, stepName);
                return false;
            }
        }

        private void AddCleanupError(Exception error, string stepName)
        {
            if (m_CleanupErrors == null)
            {
                m_CleanupErrors = new List<Exception>();
            }

            m_CleanupErrors.Add(error);
            Debug.LogError("HybridUI '" + m_Definition.Id + "' " + Id + " cleanup step '" + stepName + "' threw: " + error);
        }

        private void TransitionTo(UIState next)
        {
            int phase = UITransitionTable.PhaseOf(m_State, next);
            if (phase == UITransitionTable.NotAllowed)
            {
                throw new InvalidOperationException("UI state " + m_State + " → " + next + " is not allowed.");
            }

            if (phase > UITransitionTable.CurrentPhase)
            {
                throw new InvalidOperationException("UI state " + m_State + " → " + next + " is enabled in Phase " + phase + ".");
            }

            m_State = next;
        }
    }
}
