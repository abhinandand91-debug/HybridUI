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
        private const string UndoName = "Bake uGUI Layers";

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
            HybridUISettings settings = BakerUtility.ReadSettings(root);
            Transform backendTransform = BakerUtility.GetOrCreateChild(root.transform, BackendName, true, recordUndo, UndoName);
            UGUIBackendRoot backendRoot = BakerUtility.GetOrAddComponent<UGUIBackendRoot>(backendTransform.gameObject, recordUndo);
            Transform pool = BakerUtility.GetOrCreateChild(backendTransform, PoolName, true, recordUndo, UndoName);
            pool.gameObject.SetActive(false);

            List<UGUILayer> layers = new List<UGUILayer>();
            foreach (LayerDefinition layer in settings.Layers)
            {
                layers.Add(new UGUILayer(layer.Id.Value, BakeLayer(backendTransform, layer, recordUndo)));
            }

            BakerUtility.WarnAboutUnknownLayers(backendTransform, LayerPrefix, childName => layers.Exists(layer => LayerPrefix + layer.Id == childName));
            WriteBackendRoot(backendRoot, layers, pool);
            return backendRoot;
        }

        private static Canvas BakeLayer(Transform backendTransform, LayerDefinition layer, bool recordUndo)
        {
            Transform layerTransform = BakerUtility.GetOrCreateChild(backendTransform, LayerPrefix + layer.Id.Value, true, recordUndo, UndoName);
            Canvas canvas = BakerUtility.GetOrAddComponent<Canvas>(layerTransform.gameObject, recordUndo);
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
    }
}
