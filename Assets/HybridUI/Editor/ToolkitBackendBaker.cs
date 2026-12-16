using System;
using System.Collections.Generic;
using System.IO;
using HybridUI.Core;
using HybridUI.Toolkit;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UIElements;

namespace HybridUI.Editor
{
    // Bakes the UI Toolkit backend under a HybridUIRoot (ADR-0009): a "UI Toolkit" child with ToolkitBackendRoot and
    // one UIDocument per HybridUISettings layer. Each layer gets its own PanelSettings, whose sorting order is the
    // layer order. Baking again updates orders and adds new layers; it never deletes anything.
    public static class ToolkitBackendBaker
    {
        private const string MenuPath = "GameObject/HybridUI/Bake Toolkit Layers";
        private const string BackendName = "UI Toolkit";
        private const string LayerPrefix = "Layer ";
        private const string UndoName = "Bake Toolkit Layers";

        [MenuItem(MenuPath, false, 11)]
        private static void BakeSelected()
        {
            HybridUIRoot root = Selection.activeGameObject.GetComponent<HybridUIRoot>();
            PanelSettings template = ReadTemplate(root);
            Bake(root, layer => GetOrCreateLayerAsset(template, layer), true);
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

        // panelSettingsForLayer supplies each layer's PanelSettings (the menu command uses GetOrCreateLayerAsset);
        // the baker sets its sorting order to the layer order.
        public static ToolkitBackendRoot Bake(HybridUIRoot root, Func<LayerDefinition, PanelSettings> panelSettingsForLayer, bool recordUndo)
        {
            if (panelSettingsForLayer == null)
            {
                throw new ArgumentNullException(nameof(panelSettingsForLayer));
            }

            HybridUISettings settings = BakerUtility.ReadSettings(root);
            Transform backendTransform = BakerUtility.GetOrCreateChild(root.transform, BackendName, false, recordUndo, UndoName);
            ToolkitBackendRoot backendRoot = BakerUtility.GetOrAddComponent<ToolkitBackendRoot>(backendTransform.gameObject, recordUndo);

            List<ToolkitLayer> layers = new List<ToolkitLayer>();
            foreach (LayerDefinition layer in settings.Layers)
            {
                PanelSettings panelSettings = panelSettingsForLayer(layer);
                if (panelSettings == null)
                {
                    throw new InvalidOperationException("No PanelSettings for Toolkit layer '" + layer.Id + "'.");
                }

                layers.Add(new ToolkitLayer(layer.Id.Value, BakeLayer(backendTransform, layer, panelSettings, recordUndo)));
            }

            BakerUtility.WarnAboutUnknownLayers(backendTransform, LayerPrefix, childName => layers.Exists(layer => LayerPrefix + layer.Id == childName));
            WriteBackendRoot(backendRoot, layers);
            return backendRoot;
        }

        // The layer's PanelSettings asset next to the template, in "<template name> Layers/<layer id>.asset". Made
        // as a copy of the template if missing; an existing one keeps its own edits.
        public static PanelSettings GetOrCreateLayerAsset(PanelSettings template, LayerDefinition layer)
        {
            string templatePath = AssetDatabase.GetAssetPath(template);
            if (string.IsNullOrEmpty(templatePath))
            {
                throw new InvalidOperationException("The PanelSettings template must be an asset.");
            }

            string folder = Path.GetDirectoryName(templatePath).Replace('\\', '/') + "/" + template.name + " Layers";
            if (!AssetDatabase.IsValidFolder(folder))
            {
                AssetDatabase.CreateFolder(Path.GetDirectoryName(folder).Replace('\\', '/'), Path.GetFileName(folder));
            }

            string path = folder + "/" + layer.Id.Value + ".asset";
            PanelSettings existing = AssetDatabase.LoadAssetAtPath<PanelSettings>(path);
            if (existing != null)
            {
                return existing;
            }

            PanelSettings created = ScriptableObject.CreateInstance<PanelSettings>();
            EditorUtility.CopySerialized(template, created);
            created.name = layer.Id.Value;
            AssetDatabase.CreateAsset(created, path);
            return created;
        }

        private static PanelSettings ReadTemplate(HybridUIRoot root)
        {
            for (int childIndex = 0; childIndex < root.transform.childCount; childIndex++)
            {
                ToolkitBackendRoot backendRoot = root.transform.GetChild(childIndex).GetComponent<ToolkitBackendRoot>();
                if (backendRoot != null)
                {
                    PanelSettings template = new SerializedObject(backendRoot).FindProperty("m_PanelSettingsTemplate").objectReferenceValue as PanelSettings;
                    if (template != null)
                    {
                        return template;
                    }
                }
            }

            throw new InvalidOperationException("Add a ToolkitBackendRoot under '" + root.name + "' (child '" + BackendName + "') and assign its PanelSettings template, then bake again.");
        }

        private static UIDocument BakeLayer(Transform backendTransform, LayerDefinition layer, PanelSettings panelSettings, bool recordUndo)
        {
            Transform layerTransform = BakerUtility.GetOrCreateChild(backendTransform, LayerPrefix + layer.Id.Value, false, recordUndo, UndoName);
            GameObject layerObject = layerTransform.gameObject;
            UIDocument document = layerObject.GetComponent<UIDocument>();
            if (document == null)
            {
                // Added while inactive, so the document never enables without its PanelSettings.
                bool wasActive = layerObject.activeSelf;
                layerObject.SetActive(false);
                document = BakerUtility.GetOrAddComponent<UIDocument>(layerObject, recordUndo);
                document.panelSettings = panelSettings;
                layerObject.SetActive(wasActive);
            }
            else
            {
                document.panelSettings = panelSettings;
            }

            panelSettings.sortingOrder = layer.Order.Value;
            if (EditorUtility.IsPersistent(panelSettings))
            {
                EditorUtility.SetDirty(panelSettings);
            }

            return document;
        }

        private static void WriteBackendRoot(ToolkitBackendRoot backendRoot, List<ToolkitLayer> layers)
        {
            SerializedObject serialized = new SerializedObject(backendRoot);
            SerializedProperty layerList = serialized.FindProperty("m_Layers");
            layerList.arraySize = layers.Count;
            for (int layerIndex = 0; layerIndex < layers.Count; layerIndex++)
            {
                SerializedProperty entry = layerList.GetArrayElementAtIndex(layerIndex);
                entry.FindPropertyRelative("m_Id").stringValue = layers[layerIndex].Id;
                entry.FindPropertyRelative("m_Document").objectReferenceValue = layers[layerIndex].Document;
            }

            serialized.ApplyModifiedProperties();
        }
    }
}
