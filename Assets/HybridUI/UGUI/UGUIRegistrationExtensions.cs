using HybridUI.Core;
using UnityEngine;
using UnityEngine.UI;

namespace HybridUI.UGUI
{
    public static class UGUIRegistrationExtensions
    {
        // Declares the uGUI view of a registration. Catalog validation then requires the definition's uGUI prefab
        // to have TView, a Canvas, a CanvasGroup and a GraphicRaycaster on its root.
        public static UIRegistration WithUGUIView<TView>(this UIRegistration registration)
            where TView : UGUIView
        {
            registration.AddViewCheck(UIBackendKind.UGUI, typeof(TView), CheckPrefab<TView>);
            return registration;
        }

        private static string CheckPrefab<TView>(Object asset)
            where TView : UGUIView
        {
            GameObject prefab = asset as GameObject;
            if (prefab == null)
            {
                return "is not a prefab";
            }

            if (prefab.GetComponent<TView>() == null)
            {
                return "has no " + typeof(TView).Name + " on its root";
            }

            if (prefab.GetComponent<Canvas>() == null || prefab.GetComponent<CanvasGroup>() == null || prefab.GetComponent<GraphicRaycaster>() == null)
            {
                return "needs a Canvas, a CanvasGroup and a GraphicRaycaster on its root";
            }

            return null;
        }
    }
}
