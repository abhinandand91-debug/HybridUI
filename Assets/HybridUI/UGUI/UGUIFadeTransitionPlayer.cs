using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using HybridUI.Core;
using UnityEngine;

namespace HybridUI.UGUI
{
    // Plays "none" and "fade" by CanvasGroup alpha. Fades are advanced by HybridUIRoot (UGUIBackend.Advance) with unscaled
    // time; starting or finishing a fade allocates, advancing does not.
    internal sealed class UGUIFadeTransitionPlayer : IUITransitionPlayer
    {
        public static readonly TransitionId Fade = new TransitionId("fade");

        private readonly List<ActiveFade> m_Active = new List<ActiveFade>();
        private readonly List<ActiveFade> m_Finished = new List<ActiveFade>();
        private readonly float m_Seconds;

        public UGUIFadeTransitionPlayer(float seconds)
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
            CanvasGroup group = UGUILayerHost.AsUGUIView(view).Root.Group;
            float target = direction == UITransitionDirection.Show ? 1f : 0f;
            if (transition != TransitionId.None && transition != Fade)
            {
                throw new NotSupportedException("The uGUI backend has no transition '" + transition + "' (it plays 'none' and 'fade').");
            }

            if (transition == TransitionId.None || m_Seconds <= 0f || snap.IsCancellationRequested)
            {
                group.alpha = target;
                return Task.CompletedTask;
            }

            float start = direction == UITransitionDirection.Show ? 0f : group.alpha;
            group.alpha = start;
            ActiveFade fade = new ActiveFade(group, start, target);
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
                bool groupAlive = TrySetAlpha(fade, Mathf.Lerp(fade.Start, fade.Target, progress));
                if (progress >= 1f || !groupAlive)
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

        private void Snap(ActiveFade fade)
        {
            if (!m_Active.Remove(fade))
            {
                return;
            }

            TrySetAlpha(fade, fade.Target);
            Complete(fade);
        }

        // A view destroyed with its root (for example when the HybridUIRoot GameObject is destroyed) ends its fade
        // without touching the destroyed CanvasGroup. False if the group is gone.
        private static bool TrySetAlpha(ActiveFade fade, float alpha)
        {
            if (fade.Group == null)
            {
                return false;
            }

            fade.Group.alpha = alpha;
            return true;
        }

        private static void Complete(ActiveFade fade)
        {
            fade.Registration.Dispose();
            fade.Completion.TrySetResult(true);
        }

        private sealed class ActiveFade
        {
            public ActiveFade(CanvasGroup group, float start, float target)
            {
                Group = group;
                Start = start;
                Target = target;
            }

            public CanvasGroup Group { get; }

            public float Start { get; }

            public float Target { get; }

            public float Elapsed { get; set; }

            public CancellationTokenRegistration Registration { get; set; }

            public TaskCompletionSource<bool> Completion { get; } = new TaskCompletionSource<bool>();
        }
    }
}
