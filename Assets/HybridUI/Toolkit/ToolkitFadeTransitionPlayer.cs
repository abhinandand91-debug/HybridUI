using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using HybridUI.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace HybridUI.Toolkit
{
    // Plays "none" and "fade" by the view tree's style.opacity. Fades are advanced by HybridUIRoot
    // (ToolkitBackend.Advance) with unscaled time; starting or finishing a fade allocates, advancing does not.
    internal sealed class ToolkitFadeTransitionPlayer : IUITransitionPlayer
    {
        public static readonly TransitionId Fade = new TransitionId("fade");

        private readonly List<ActiveFade> m_Active = new List<ActiveFade>();
        private readonly List<ActiveFade> m_Finished = new List<ActiveFade>();
        private readonly float m_Seconds;

        public ToolkitFadeTransitionPlayer(float seconds)
        {
            m_Seconds = seconds;
        }

        public int ActiveCount
        {
            get
            {
                return m_Active.Count;
            }
        }

        public Task PlayAsync(IUIView view, TransitionId transition, UITransitionDirection direction, CancellationToken snap)
        {
            VisualElement element = ToolkitLayerHost.AsToolkitView(view).RenderRoot.Tree;
            float target = direction == UITransitionDirection.Show ? 1f : 0f;
            if (transition != TransitionId.None && transition != Fade)
            {
                throw new NotSupportedException("The Toolkit backend has no transition '" + transition + "' (it plays 'none' and 'fade').");
            }

            if (transition == TransitionId.None || m_Seconds <= 0f || snap.IsCancellationRequested)
            {
                element.style.opacity = target;
                return Task.CompletedTask;
            }

            float start = direction == UITransitionDirection.Show ? 0f : CurrentOpacity(element);
            element.style.opacity = start;
            ActiveFade fade = new ActiveFade(element, start, target);
            m_Active.Add(fade);
            fade.Registration = snap.Register(() => Snap(fade));
            return fade.Completion.Task;
        }

        public void Advance(float unscaledDeltaTime)
        {
            for (int fadeIndex = m_Active.Count - 1; fadeIndex >= 0; fadeIndex--)
            {
                ActiveFade fade = m_Active[fadeIndex];
                fade.Elapsed += unscaledDeltaTime;
                float progress = Mathf.Clamp01(fade.Elapsed / m_Seconds);
                fade.Element.style.opacity = Mathf.Lerp(fade.Start, fade.Target, progress);
                if (progress >= 1f)
                {
                    m_Active.RemoveAt(fadeIndex);
                    m_Finished.Add(fade);
                }
            }

            // Completion can resume lifecycle code that starts or snaps other fades, so it runs after the loop.
            for (int finishedIndex = 0; finishedIndex < m_Finished.Count; finishedIndex++)
            {
                Complete(m_Finished[finishedIndex]);
            }

            m_Finished.Clear();
        }

        // The effective opacity: the inline value if one is set (keyword Undefined means "a value is set"),
        // otherwise the resolved style (USS) while the element is in a panel, otherwise fully opaque.
        internal static float CurrentOpacity(VisualElement element)
        {
            StyleFloat inline = element.style.opacity;
            if (inline.keyword == StyleKeyword.Undefined)
            {
                return inline.value;
            }

            if (element.panel != null)
            {
                return element.resolvedStyle.opacity;
            }

            return 1f;
        }

        private void Snap(ActiveFade fade)
        {
            if (!m_Active.Remove(fade))
            {
                return;
            }

            fade.Element.style.opacity = fade.Target;
            Complete(fade);
        }

        private static void Complete(ActiveFade fade)
        {
            fade.Registration.Dispose();
            fade.Completion.TrySetResult(true);
        }

        private sealed class ActiveFade
        {
            public ActiveFade(VisualElement element, float start, float target)
            {
                Element = element;
                Start = start;
                Target = target;
            }

            public VisualElement Element { get; }

            public float Start { get; }

            public float Target { get; }

            public float Elapsed { get; set; }

            public CancellationTokenRegistration Registration { get; set; }

            public TaskCompletionSource<bool> Completion { get; } = new TaskCompletionSource<bool>();
        }
    }
}
