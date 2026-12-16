using System;
using System.Collections.Generic;
using HybridUI.Core;
using HybridUI.UGUI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HybridUI.Editor
{
    // Bakes the uGUI backend under a HybridUIRoot: a "uGUI" child with UGUIBackendRoot, one screen-space Canvas per
    // HybridUISettings layer (sorting order = layer order) and an inactive "Pool" container (ADR-0005).
    // Baking again updates orders and adds new layers; it never deletes anything.
    public static class UGUIBackendBaker
    {
        private const string MenuPath = "GameObject/HybridUI/Bake uGUI Layers";
        private const string BackendName = "uGUI";
        private const string PoolName = "Pool";
        private const string LayerPrefix = "Layer ";

        [MenuItem(MenuPath, false, 10)]
        private static void BakeSelected()
        {
            HybridUIRoot root = Selection.activeGameObject.GetComponent<HybridUIRoot>();
            Bake(root, true);
            if (!Application.isPlaying)
            {
                EditorSceneManager.MarkSceneDirty(root.gameObject.scene);
            }
        }

        [MenuItem(MenuPath, true)]
        private static bool CanBakeSelected()
        {
            return Selection.activeGameObject != null && Selection.activeGameObject.GetComponent<HybridUIRoot>() != null;
        }

        public static UGUIBackendRoot Bake(HybridUIRoot root, bool recordUndo)
        {
            HybridUISettings settings = ReadSettings(root);
            Transform backendTransform = GetOrCreateChild(root.transform, BackendName, recordUndo);
            UGUIBackendRoot backendRoot = GetOrAddComponent<UGUIBackendRoot>(backendTransform.gameObject, recordUndo);
            Transform pool = GetOrCreateChild(backendTransform, PoolName, recordUndo);
            pool.gameObject.SetActive(false);

            List<UGUILayer> layers = new List<UGUILayer>();
            foreach (LayerDefinition layer in settings.Layers)
            {
                layers.Add(new UGUILayer(layer.Id.Value, BakeLayer(backendTransform, layer, recordUndo)));
            }

            WarnAboutUnknownLayers(backendTransform, layers);
            WriteBackendRoot(backendRoot, layers, pool);
            return backendRoot;
        }

        private static HybridUISettings ReadSettings(HybridUIRoot root)
        {
            HybridUISettings settings = new SerializedObject(root).FindProperty("m_Settings").objectReferenceValue as HybridUISettings;
            if (settings == null)
            {
                throw new InvalidOperationException("HybridUIRoot '" + root.name + "' has no HybridUISettings; assign them before baking.");
            }

            return settings;
        }

        private static Canvas BakeLayer(Transform backendTransform, LayerDefinition layer, bool recordUndo)
        {
            Transform layerTransform = GetOrCreateChild(backendTransform, LayerPrefix + layer.Id.Value, recordUndo);
            Canvas canvas = GetOrAddComponent<Canvas>(layerTransform.gameObject, recordUndo);
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = layer.Order.Value;
            return canvas;
        }

        private static void WriteBackendRoot(UGUIBackendRoot backendRoot, List<UGUILayer> layers, Transform pool)
        {
            SerializedObject serialized = new SerializedObject(backendRoot);
            SerializedProperty layerList = serialized.FindProperty("m_Layers");
            layerList.arraySize = layers.Count;
            for (int layerIndex = 0; layerIndex < layers.Count; layerIndex++)
            {
                SerializedProperty entry = layerList.GetArrayElementAtIndex(layerIndex);
                entry.FindPropertyRelative("m_Id").stringValue = layers[layerIndex].Id;
                entry.FindPropertyRelative("m_Canvas").objectReferenceValue = layers[layerIndex].Canvas;
            }

            serialized.FindProperty("m_PoolContainer").objectReferenceValue = pool;
            serialized.ApplyModifiedProperties();
        }

        private static void WarnAboutUnknownLayers(Transform backendTransform, List<UGUILayer> layers)
        {
            for (int childIndex = 0; childIndex < backendTransform.childCount; childIndex++)
            {
                string childName = backendTransform.GetChild(childIndex).name;
                if (childName.StartsWith(LayerPrefix, StringComparison.Ordinal) && !layers.Exists(layer => LayerPrefix + layer.Id == childName))
                {
                    Debug.LogWarning("HybridUI: '" + childName + "' is not a layer in HybridUISettings; it was left in place. Delete it if it is no longer used.");
                }
            }
        }

        private static Transform GetOrCreateChild(Transform parent, string childName, bool recordUndo)
        {
            for (int childIndex = 0; childIndex < parent.childCount; childIndex++)
            {
                Transform child = parent.GetChild(childIndex);
                if (child.name == childName)
                {
                    return child;
                }
            }

            GameObject created = new GameObject(childName, typeof(RectTransform));
            created.transform.SetParent(parent, false);
            if (recordUndo)
            {
                Undo.RegisterCreatedObjectUndo(created, "Bake uGUI Layers");
            }

            return created.transform;
        }

        private static TComponent GetOrAddComponent<TComponent>(GameObject target, bool recordUndo)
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
    }
}
