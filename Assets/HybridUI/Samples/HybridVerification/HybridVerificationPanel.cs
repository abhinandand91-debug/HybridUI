using System.Collections.Generic;
using System.Threading;
using HybridUI.Core;
using HybridUI.Toolkit;
using HybridUI.UGUI;
using UnityEngine;

namespace HybridUI.Samples
{
    // Manual verification of Phase 1 (Documentation/Guides/MANUAL_VERIFICATION.md). Installs the chosen backends,
    // registers the confirm screen and dialog with a uGUI and a Toolkit view each, and draws an IMGUI control panel
    // (outside both backends) to open, complete, dismiss, cancel and destroy, showing state, result and decision.
    // Phase 2: push, replace, pop and pop to root on the screen stack; Escape or Back sends a back request.
    public sealed class HybridVerificationPanel : MonoBehaviour
    {
        public const string ScreenId = "verify.screen";
        public const string DialogId = "verify.dialog";

        private static readonly string[] s_BackendChoices = { "Auto", "uGUI", "UI Toolkit" };

        [SerializeField] private HybridUIRoot m_Root;
        [SerializeField] private UGUIBackendRoot m_UGUI;
        [SerializeField] private ToolkitBackendRoot m_Toolkit;
        [SerializeField] private VerificationBackends m_Install = VerificationBackends.Both;

        private IHybridUI m_UI;
        private CancellationTokenSource m_Lifetime;
        private UIHandle<bool> m_Handle;
        private ConfirmController m_Controller;
        private string m_Report = string.Empty;
        private int m_BackendChoice;
        private int m_Opened;
        private Vector2 m_Scroll;

        // The controller made by the last open; used by the tests that drive the built scene.
        public ConfirmController LastController
        {
            get
            {
                return m_Controller;
            }
        }

        // Null until Start; used by the tests that drive the built scene.
        public IHybridUI UI
        {
            get
            {
                return m_UI;
            }
        }

        //--------- Unity Methods ------
        private void Start()
        {
            m_UI = m_Root.Initialize(Register, InstalledBackends());
            m_Lifetime = new CancellationTokenSource();
        }

        private void Update()
        {
            if (m_UI != null && m_Root != null && Input.GetKeyDown(KeyCode.Escape))
            {
                m_UI.HandleBack();
            }
        }

        private void OnDestroy()
        {
            if (m_Lifetime != null)
            {
                m_Lifetime.Dispose();
            }
        }

        private void OnGUI()
        {
            GUILayout.BeginArea(new Rect(8f, 8f, 360f, Screen.height - 16f), GUI.skin.box);
            m_Scroll = GUILayout.BeginScrollView(m_Scroll);
            if (m_Root == null)
            {
                GUILayout.Label("HybridUIRoot destroyed. Exit Play Mode to start again.");
                DrawStatus();
            }
            else
            {
                DrawControls();
                DrawStatus();
            }

            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }
        //--------- Unity Methods ------

        private void Register(UICatalog catalog)
        {
            catalog.Screen<VerificationScreen, string, bool>(ScreenId, CreateScreen)
                .WithUGUIView<ConfirmViewUGUI>()
                .WithToolkitView(() => new ConfirmViewToolkit());
            catalog.Dialog<VerificationDialog, string, bool>(DialogId, CreateDialog)
                .WithUGUIView<ConfirmViewUGUI>()
                .WithToolkitView(() => new ConfirmViewToolkit());
        }

        private VerificationScreen CreateScreen()
        {
            VerificationScreen screen = new VerificationScreen();
            m_Controller = screen;
            return screen;
        }

        private VerificationDialog CreateDialog()
        {
            VerificationDialog dialog = new VerificationDialog();
            m_Controller = dialog;
            return dialog;
        }

        private List<IUIBackend> InstalledBackends()
        {
            List<IUIBackend> backends = new List<IUIBackend>();
            if (m_Install != VerificationBackends.ToolkitOnly)
            {
                backends.Add(m_UGUI.Backend);
            }

            if (m_Install != VerificationBackends.UGUIOnly)
            {
                backends.Add(m_Toolkit.Backend);
            }

            return backends;
        }

        private void DrawControls()
        {
            GUILayout.Label("Installed: " + m_Install);
            m_BackendChoice = GUILayout.Toolbar(m_BackendChoice, s_BackendChoices);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Open screen"))
            {
                Open<VerificationScreen>();
            }

            if (GUILayout.Button("Open dialog"))
            {
                Open<VerificationDialog>();
            }

            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Complete (true)") && m_Handle != null)
            {
                m_Handle.Close(true);
            }

            if (GUILayout.Button("Dismiss") && m_Handle != null)
            {
                m_Handle.Dismiss();
            }

            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Cancel lifetime"))
            {
                CancelLifetime();
            }

            if (GUILayout.Button("Destroy root"))
            {
                Destroy(m_Root.gameObject);
            }

            GUILayout.EndHorizontal();
            DrawStackControls();
        }

        private void DrawStackControls()
        {
            GUILayout.Label("Screen stack: " + m_UI.StackDepth);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Push screen"))
            {
                Push(false);
            }

            if (GUILayout.Button("Replace"))
            {
                Push(true);
            }

            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Pop"))
            {
                m_UI.Pop();
            }

            if (GUILayout.Button("Pop to root"))
            {
                m_UI.PopToRoot();
            }

            if (GUILayout.Button("Back (Esc)"))
            {
                m_UI.HandleBack();
            }

            GUILayout.EndHorizontal();
        }

        private void DrawStatus()
        {
            GUILayout.Label("Last handle: " + (m_Handle == null ? "-" : m_Handle.State.ToString()));
            GUILayout.Label("Last result: " + DescribeResult());
            if (m_Controller != null)
            {
                GUILayout.Label("Hooks: " + string.Join(", ", m_Controller.Hooks));
            }

            GUILayout.Label("Decision:\n" + m_Report);
        }

        private void Open<TController>()
            where TController : ConfirmController
        {
            ShowOptions options = SelectedOptions();
            m_Report = m_UI.Explain<TController>(options).ToString();
            m_Opened++;
            m_Handle = m_UI.Open<TController, string, bool>("Request " + m_Opened + ": confirm or cancel.", options, m_Lifetime.Token);
        }

        private void Push(bool replace)
        {
            ShowOptions options = SelectedOptions();
            m_Report = m_UI.Explain<VerificationScreen>(options).ToString();
            m_Opened++;
            if (replace)
            {
                string replacement = "Screen " + m_Opened + " (replaced the top)";
                m_Handle = m_UI.Replace<VerificationScreen, string, bool>(replacement, options, m_Lifetime.Token);
                return;
            }

            string message = "Screen " + m_Opened + " (stack " + (m_UI.StackDepth + 1) + ")";
            m_Handle = m_UI.Push<VerificationScreen, string, bool>(message, options, m_Lifetime.Token);
        }

        private ShowOptions SelectedOptions()
        {
            ShowOptions options = new ShowOptions();
            if (m_BackendChoice == 1)
            {
                options.Backend = UIBackendKind.UGUI;
            }
            else if (m_BackendChoice == 2)
            {
                options.Backend = UIBackendKind.Toolkit;
            }

            return options;
        }

        private string DescribeResult()
        {
            if (m_Handle == null || !m_Handle.Result.IsCompleted)
            {
                return "-";
            }

            UIResult<bool> result = m_Handle.Result.Result;
            if (result.Status == UIResultStatus.Completed)
            {
                return "Completed (" + result.Value + ")";
            }

            return result.Status.ToString();
        }

        // Cancels every instance opened so far, then starts a new lifetime for later opens.
        private void CancelLifetime()
        {
            m_Lifetime.Cancel();
            m_Lifetime.Dispose();
            m_Lifetime = new CancellationTokenSource();
        }
    }
}
