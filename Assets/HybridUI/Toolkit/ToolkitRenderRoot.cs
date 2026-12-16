using HybridUI.Core;
using UnityEngine.UIElements;

namespace HybridUI.Toolkit
{
    // A view-owned Toolkit root (ADR-0009): the view's cloned TemplateContainer, stretched over its layer. Hide is
    // style.display; input is blocked by a transparent full-size element on top, so controls keep their normal
    // (not :disabled) look during transitions. The container itself is not pickable; only its content is.
    internal sealed class ToolkitRenderRoot : IRenderRoot
    {
        public const string BlockerName = "hybridui-input-blocker";

        public ToolkitRenderRoot(TemplateContainer tree)
        {
            Tree = tree;
            Tree.pickingMode = PickingMode.Ignore;
            Stretch(Tree);
            Blocker = new VisualElement();
            Blocker.name = BlockerName;
            Blocker.pickingMode = PickingMode.Position;
            Stretch(Blocker);
            Blocker.style.display = DisplayStyle.None;
            Tree.Add(Blocker);
        }

        public TemplateContainer Tree { get; }

        public VisualElement Blocker { get; }

        public UIBackendKind Backend
        {
            get
            {
                return UIBackendKind.Toolkit;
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
            Tree.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
        }

        public void SetInteractable(bool interactable)
        {
            if (interactable)
            {
                Blocker.style.display = DisplayStyle.None;
                return;
            }

            Blocker.BringToFront();
            Blocker.style.display = DisplayStyle.Flex;
        }

        private static void Stretch(VisualElement element)
        {
            element.style.position = Position.Absolute;
            element.style.left = 0f;
            element.style.top = 0f;
            element.style.right = 0f;
            element.style.bottom = 0f;
        }
    }
}
