using System;
using HybridUI.Core;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace HybridUI.Toolkit
{
    public static class ToolkitRegistrationExtensions
    {
        // Declares the Toolkit view of a registration and the delegate that makes it (no reflection, ADR-0002).
        // Catalog validation then requires the definition's Toolkit asset to be a UXML VisualTreeAsset.
        public static UIRegistration WithToolkitView<TView>(this UIRegistration registration, Func<TView> createView)
            where TView : ToolkitView
        {
            if (createView == null)
            {
                throw new ArgumentNullException(nameof(createView));
            }

            registration.AddViewCheck(UIBackendKind.Toolkit, typeof(TView), CheckAsset, () => createView());
            return registration;
        }

        private static string CheckAsset(Object asset)
        {
            if (asset is VisualTreeAsset)
            {
                return null;
            }

            return "is not a UXML VisualTreeAsset";
        }
    }
}
