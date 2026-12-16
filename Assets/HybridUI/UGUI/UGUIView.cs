using System;
using System.Collections.Generic;
using HybridUI.Core;
using UnityEngine;
using UnityEngine.UI;

namespace HybridUI.UGUI
{
    // Base class for uGUI views (ADR-0002). The prefab root carries the view's own nested Canvas, CanvasGroup and
    // GraphicRaycaster (ADR-0005). Add widget callbacks in OnBind; remove them and reset displayed values in OnUnbind.
    // A view never ticks, never uses Update and keeps no instance state after OnUnbind.
    [RequireComponent(typeof(Canvas), typeof(CanvasGroup), typeof(GraphicRaycaster))]
    public abstract class UGUIView : MonoBehaviour, IUIView
    {
        private UGUIRenderRoot m_Root;
        private IRenderRoot[] m_Roots;

        public IReadOnlyList<IRenderRoot> Roots
        {
            get
            {
                if (m_Roots == null)
                {
                    throw new InvalidOperationException("View " + name + " was not created by the uGUI view factory.");
                }

                return m_Roots;
            }
        }

        internal UGUIRenderRoot Root
        {
            get
            {
                return m_Root;
            }
        }

        void IUIView.Bind()
        {
            OnBind();
        }

        void IUIView.Unbind()
        {
            OnUnbind();
        }

        protected abstract void OnBind();

        protected abstract void OnUnbind();

        // Called once by the factory after instantiation; finds the root components, never adds any.
        internal void InitializeRoot()
        {
            Canvas canvas = GetComponent<Canvas>();
            CanvasGroup group = GetComponent<CanvasGroup>();
            GraphicRaycaster raycaster = GetComponent<GraphicRaycaster>();
            if (canvas == null || group == null || raycaster == null)
            {
                throw new InvalidOperationException("View " + name + " needs a Canvas, a CanvasGroup and a GraphicRaycaster on its root.");
            }

            m_Root = new UGUIRenderRoot(canvas, group);
            m_Roots = new IRenderRoot[] { m_Root };
        }
    }
}
