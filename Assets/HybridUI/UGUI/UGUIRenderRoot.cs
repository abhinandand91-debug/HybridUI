using HybridUI.Core;
using UnityEngine;

namespace HybridUI.UGUI
{
    // A view-owned uGUI root: the view's nested Canvas (drawing) and CanvasGroup (input and fades).
    internal sealed class UGUIRenderRoot : IRenderRoot
    {
        public UGUIRenderRoot(Canvas canvas, CanvasGroup group)
        {
            Canvas = canvas;
            Group = group;
        }

        public Canvas Canvas { get; }

        public CanvasGroup Group { get; }

        public UIBackendKind Backend
        {
            get
            {
                return UIBackendKind.UGUI;
            }
        }

        public RootOwnership Ownership
        {
            get
            {
                return RootOwnership.ViewOwned;
            }
        }

        public void SetVisible(bool visible)
        {
            Canvas.enabled = visible;
        }

        public void SetInteractable(bool interactable)
        {
            Group.interactable = interactable;
            Group.blocksRaycasts = interactable;
        }
    }
}
