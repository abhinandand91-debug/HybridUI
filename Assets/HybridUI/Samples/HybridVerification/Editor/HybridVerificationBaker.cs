using System;
using System.IO;
using HybridUI.Core;
using HybridUI.Editor;
using HybridUI.Toolkit;
using HybridUI.UGUI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.UIElements;
using Button = UnityEngine.UI.Button;
using Image = UnityEngine.UI.Image;
using Object = UnityEngine.Object;

namespace HybridUI.Samples.Editor
{
    // Builds the manual verification scene (Phase 1 step 8): settings, registry, a confirm screen and dialog with a
    // uGUI prefab and a UXML view each, a PanelSettings template, and a scene with both backends baked. Existing
    // assets in the Generated folder are reused, never deleted; an existing scene is replaced only when allowed.
    public static class HybridVerificationBaker
    {
        public const string SampleFolder = "Assets/HybridUI/Samples/HybridVerification";
        public const string ScenePath = SampleFolder + "/HybridVerification.unity";
        private const string MenuPath = "Tools/HybridUI/Build Hybrid Verification Scene";
        private const string Generated = "Generated";

        [MenuItem(MenuPath)]
        private static void BuildFromMenu()
        {
            bool sceneExists = File.Exists(ScenePath);
            if (sceneExists && !EditorUtility.DisplayDialog("HybridUI", ScenePath + " exists. Replace the scene? Generated assets are kept.", "Replace", "Cancel"))
            {
                return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            Build(SampleFolder, true);
            Debug.Log("HybridUI: built " + ScenePath + ". Follow Documentation/Guides/MANUAL_VERIFICATION.md.");
        }

        // For batchmode: Unity -executeMethod HybridUI.Samples.Editor.HybridVerificationBaker.BuildInBatchMode
        public static void BuildInBatchMode()
        {
            Build(SampleFolder, true);
        }

        // Builds into folder (assets in folder/Generated, scene at folder/HybridVerification.unity). Returns the
        // scene path. Refuses to replace an existing scene unless replaceScene is true.
        public static string Build(string folder, bool replaceScene)
        {
            string scenePath = folder + "/HybridVerification.unity";
            if (File.Exists(scenePath) && !replaceScene)
            {
                throw new InvalidOperationException(scenePath + " exists; pass replaceScene to rebuild it.");
            }

            // The new scene first: opening it unloads unused assets, which would invalidate assets made before it.
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            string generated = EnsureFolder(folder, Generated);
            VerificationAssets assets = CreateAssets(folder, generated);
            BuildScene(assets);
            EditorSceneManager.SaveScene(scene, scenePath);
            AssetDatabase.SaveAssets();
            return scenePath;
        }

        // The uGUI confirm view: backdrop, orange panel, title, message and two buttons. Used by the baker for the
        // prefab and by the tests for templates.
        public static GameObject BuildUGUIView(string viewName, Transform parent)
        {
            GameObject root = new GameObject(viewName, typeof(RectTransform));
            root.transform.SetParent(parent, false);
            ConfirmViewUGUI view = root.AddComponent<ConfirmViewUGUI>();
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            Image backdrop = AddImage("Backdrop", root.transform, new Color(0f, 0f, 0f, 0.35f));
            Stretch(backdrop.rectTransform);
            Image panel = AddImage("Panel", root.transform, new Color(0.85f, 0.45f, 0.1f, 1f));
            panel.rectTransform.sizeDelta = new Vector2(420f, 200f);
            AddText("Title", panel.transform, font, "uGUI", 14, new Vector2(0f, 75f));
            Text message = AddText("Message", panel.transform, font, string.Empty, 22, new Vector2(0f, 20f));
            Button cancel = AddButton("Cancel", panel.transform, font, new Vector2(-70f, -60f));
            Button confirm = AddButton("Confirm", panel.transform, font, new Vector2(70f, -60f));

            SerializedObject serialized = new SerializedObject(view);
            serialized.FindProperty("m_Message").objectReferenceValue = message;
            serialized.FindProperty("m_Confirm").objectReferenceValue = confirm;
            serialized.FindProperty("m_Cancel").objectReferenceValue = cancel;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return root;
        }

        private static VerificationAssets CreateAssets(string folder, string generated)
        {
            VerificationAssets assets = new VerificationAssets();
            assets.Prefab = GetOrCreatePrefab(generated + "/ConfirmViewUGUI.prefab");
            assets.Uxml = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(folder + "/ConfirmView.uxml");
            ThemeStyleSheet theme = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(folder + "/VerificationTheme.tss");
            if (assets.Uxml == null || theme == null)
            {
                throw new InvalidOperationException("ConfirmView.uxml and VerificationTheme.tss must be in " + folder + ".");
            }

            assets.PanelTemplate = GetOrCreateAsset(generated + "/VerificationPanel.asset", () => CreatePanelTemplate(theme));
            assets.Settings = GetOrCreateAsset(generated + "/VerificationSettings.asset", CreateSettings);
            UIDefinition screen = GetOrCreateAsset(generated + "/VerifyScreen.asset", () => CreateDefinition(HybridVerificationPanel.ScreenId, UICategory.Screen, assets));
            UIDefinition dialog = GetOrCreateAsset(generated + "/VerifyDialog.asset", () => CreateDefinition(HybridVerificationPanel.DialogId, UICategory.Dialog, assets));
            assets.Registry = GetOrCreateAsset(generated + "/VerificationRegistry.asset", () => CreateRegistry(screen, dialog));
            return assets;
        }

        private static void BuildScene(VerificationAssets assets)
        {
            GameObject cameraObject = new GameObject("Main Camera", typeof(Camera));
            cameraObject.tag = "MainCamera";
            cameraObject.GetComponent<Camera>().clearFlags = CameraClearFlags.SolidColor;
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

            HybridUIRoot root = new GameObject("HybridUIRoot").AddComponent<HybridUIRoot>();
            SetReferences(root, ("m_Settings", assets.Settings), ("m_Registry", assets.Registry));
            UGUIBackendRoot ugui = UGUIBackendBaker.Bake(root, false);
            Transform toolkitTransform = BakerUtility.GetOrCreateChild(root.transform, "UI Toolkit", false, false, string.Empty);
            ToolkitBackendRoot toolkitRoot = toolkitTransform.gameObject.AddComponent<ToolkitBackendRoot>();
            SetReferences(toolkitRoot, ("m_PanelSettingsTemplate", assets.PanelTemplate));
            ToolkitBackendBaker.Bake(root, layer => ToolkitBackendBaker.GetOrCreateLayerAsset(assets.PanelTemplate, layer), false);

            HybridVerificationPanel panel = new GameObject("Verification Panel").AddComponent<HybridVerificationPanel>();
            SetReferences(panel, ("m_Root", root), ("m_UGUI", ugui), ("m_Toolkit", toolkitRoot));
        }

        private static GameObject GetOrCreatePrefab(string path)
        {
            GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null)
            {
                return existing;
            }

            GameObject built = BuildUGUIView("ConfirmViewUGUI", null);
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(built, path);
            Object.DestroyImmediate(built);
            return prefab;
        }

        private static T GetOrCreateAsset<T>(string path, Func<T> create)
            where T : Object
        {
            T existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing != null)
            {
                return existing;
            }

            T created = create();
            AssetDatabase.CreateAsset(created, path);
            return created;
        }

        private static PanelSettings CreatePanelTemplate(ThemeStyleSheet theme)
        {
            PanelSettings template = ScriptableObject.CreateInstance<PanelSettings>();
            template.themeStyleSheet = theme;
            template.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            template.referenceResolution = new Vector2Int(1280, 720);
            return template;
        }

        // Fades, CacheOne pooling; screens default to uGUI (project) and dialogs to UI Toolkit (category), so the
        // automatic choice differs per category.
        private static HybridUISettings CreateSettings()
        {
            HybridUISettings settings = ScriptableObject.CreateInstance<HybridUISettings>();
            SerializedObject serialized = new SerializedObject(settings);
            SerializedProperty transitions = serialized.FindProperty("m_Transitions");
            transitions.arraySize = 1;
            transitions.GetArrayElementAtIndex(0).stringValue = "fade";
            serialized.FindProperty("m_ProjectTransition").stringValue = "fade";
            SetOptional(serialized.FindProperty("m_ProjectPooling"), (int)PoolingPolicy.CacheOne);
            SetOptional(serialized.FindProperty("m_ProjectBackend"), (int)UIBackendKind.UGUI);
            SerializedProperty categories = serialized.FindProperty("m_CategoryDefaults");
            categories.arraySize = 1;
            SerializedProperty dialog = categories.GetArrayElementAtIndex(0);
            dialog.FindPropertyRelative("m_Category").intValue = (int)UICategory.Dialog;
            SetOptional(dialog.FindPropertyRelative("m_Backend"), (int)UIBackendKind.Toolkit);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return settings;
        }

        private static UIDefinition CreateDefinition(string id, UICategory category, VerificationAssets assets)
        {
            UIDefinition definition = ScriptableObject.CreateInstance<UIDefinition>();
            SerializedObject serialized = new SerializedObject(definition);
            serialized.FindProperty("m_Id").stringValue = id;
            serialized.FindProperty("m_Category").intValue = (int)category;
            SerializedProperty views = serialized.FindProperty("m_Views");
            views.arraySize = 2;
            SetView(views.GetArrayElementAtIndex(0), UIBackendKind.UGUI, assets.Prefab);
            SetView(views.GetArrayElementAtIndex(1), UIBackendKind.Toolkit, assets.Uxml);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return definition;
        }

        private static UIRegistry CreateRegistry(UIDefinition screen, UIDefinition dialog)
        {
            UIRegistry registry = ScriptableObject.CreateInstance<UIRegistry>();
            SerializedObject serialized = new SerializedObject(registry);
            SerializedProperty definitions = serialized.FindProperty("m_Definitions");
            definitions.arraySize = 2;
            definitions.GetArrayElementAtIndex(0).objectReferenceValue = screen;
            definitions.GetArrayElementAtIndex(1).objectReferenceValue = dialog;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return registry;
        }

        private static void SetView(SerializedProperty view, UIBackendKind backend, Object asset)
        {
            view.FindPropertyRelative("m_Backend").intValue = (int)backend;
            view.FindPropertyRelative("m_Asset").objectReferenceValue = asset;
        }

        private static void SetOptional(SerializedProperty optional, int value)
        {
            optional.FindPropertyRelative("m_HasValue").boolValue = true;
            optional.FindPropertyRelative("m_Value").intValue = value;
        }

        private static void SetReferences(Object target, params (string Field, Object Value)[] references)
        {
            SerializedObject serialized = new SerializedObject(target);
            foreach ((string field, Object value) in references)
            {
                serialized.FindProperty(field).objectReferenceValue = value;
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static string EnsureFolder(string parent, string child)
        {
            string path = parent + "/" + child;
            if (!AssetDatabase.IsValidFolder(path))
            {
                AssetDatabase.CreateFolder(parent, child);
            }

            return path;
        }

        private static Image AddImage(string imageName, Transform parent, Color color)
        {
            GameObject imageObject = new GameObject(imageName, typeof(RectTransform), typeof(Image));
            imageObject.transform.SetParent(parent, false);
            Image image = imageObject.GetComponent<Image>();
            image.color = color;
            return image;
        }

        private static Text AddText(string textName, Transform parent, Font font, string content, int size, Vector2 position)
        {
            GameObject textObject = new GameObject(textName, typeof(RectTransform), typeof(Text));
            textObject.transform.SetParent(parent, false);
            Text text = textObject.GetComponent<Text>();
            text.font = font;
            text.text = content;
            text.fontSize = size;
            text.color = Color.white;
            text.alignment = TextAnchor.MiddleCenter;
            text.raycastTarget = false;
            text.rectTransform.sizeDelta = new Vector2(400f, 50f);
            text.rectTransform.anchoredPosition = position;
            return text;
        }

        private static Button AddButton(string buttonName, Transform parent, Font font, Vector2 position)
        {
            Image image = AddImage(buttonName, parent, Color.white);
            image.rectTransform.sizeDelta = new Vector2(120f, 44f);
            image.rectTransform.anchoredPosition = position;
            Button button = image.gameObject.AddComponent<Button>();
            Text label = AddText("Label", image.transform, font, buttonName, 18, Vector2.zero);
            label.color = Color.black;
            label.rectTransform.sizeDelta = new Vector2(120f, 44f);
            return button;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private sealed class VerificationAssets
        {
            public GameObject Prefab { get; set; }

            public VisualTreeAsset Uxml { get; set; }

            public PanelSettings PanelTemplate { get; set; }

            public HybridUISettings Settings { get; set; }

            public UIRegistry Registry { get; set; }
        }
    }
}
