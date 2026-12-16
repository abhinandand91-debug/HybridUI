using System;
using HybridUI.Core;
using UnityEditor;
using UnityEngine;

namespace HybridUI.Editor
{
    // Shared by the backend bakers: find-or-create children and components, never delete.
    internal static class BakerUtility
    {
        public static HybridUISettings ReadSettings(HybridUIRoot root)
        {
            HybridUISettings settings = new SerializedObject(root).FindProperty("m_Settings").objectReferenceValue as HybridUISettings;
            if (settings == null)
            {
                throw new InvalidOperationException("HybridUIRoot '" + root.name + "' has no HybridUISettings; assign them before baking.");
            }

            return settings;
        }

        public static Transform GetOrCreateChild(Transform parent, string childName, bool rectTransform, bool recordUndo, string undoName)
        {
            for (int childIndex = 0; childIndex < parent.childCount; childIndex++)
            {
                Transform child = parent.GetChild(childIndex);
                if (child.name == childName)
                {
                    return child;
                }
            }

            GameObject created = rectTransform ? new GameObject(childName, typeof(RectTransform)) : new GameObject(childName);
            created.transform.SetParent(parent, false);
            if (recordUndo)
            {
                Undo.RegisterCreatedObjectUndo(created, undoName);
            }

            return created.transform;
        }

        public static TComponent GetOrAddComponent<TComponent>(GameObject target, bool recordUndo)
            where TComponent : Component
        {
            TComponent component = target.GetComponent<TComponent>();
            if (component != null)
            {
                return component;
            }

            if (recordUndo)
            {
                return Undo.AddComponent<TComponent>(target);
            }

            return target.AddComponent<TComponent>();
        }

        // Children named with the layer prefix that are not layers in the settings are left in place and reported.
        public static void WarnAboutUnknownLayers(Transform backendTransform, string layerPrefix, Predicate<string> isKnownLayerObject)
        {
            for (int childIndex = 0; childIndex < backendTransform.childCount; childIndex++)
            {
                string childName = backendTransform.GetChild(childIndex).name;
                if (childName.StartsWith(layerPrefix, StringComparison.Ordinal) && !isKnownLayerObject(childName))
                {
                    Debug.LogWarning("HybridUI: '" + backendTransform.name + "/" + childName + "' is not a layer in HybridUISettings; it was left in place. Delete it if it is no longer used.");
                }
            }
        }
    }
}
