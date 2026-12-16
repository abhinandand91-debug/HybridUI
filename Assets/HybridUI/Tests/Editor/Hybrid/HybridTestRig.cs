using System;
using System.Collections.Generic;
using HybridUI.Core;
using HybridUI.Editor;
using HybridUI.Samples;
using HybridUI.Samples.Editor;
using HybridUI.Toolkit;
using HybridUI.UGUI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace HybridUI.Tests
{
    // Both backends baked under one HybridUIRoot, with the sample confirm screen and dialog (a uGUI template and the
    // sample UXML each). Screens default to uGUI (project) and dialogs to UI Toolkit (category). Initialize chooses
    // which backends are installed. Destroys everything on Dispose.
    internal sealed class HybridTestRig : IDisposable
    {
        private readonly TestAssetScope m_Assets = new TestAssetScope();
        private readonly List<PanelSettings> m_PanelSettings = new List<PanelSettings>();
        private readonly GameObject m_Templates;

        public HybridTestRig(bool fade = false, PoolingPolicy pooling = PoolingPolicy.Destroy)
        {
            m_Templates = new GameObject("Templates");
            m_Templates.SetActive(false);
            Settings = m_Assets.Settings();
            TestAssetScope.Edit(Settings, serialized =>
            {
                if (fade)
                {
                    TestAssetScope.SetStringList(serialized.FindProperty("m_Transitions"), "fade");
                    serialized.FindProperty("m_ProjectTransition").stringValue = "fade";
                }

                SetOptional(serialized.FindProperty("m_ProjectPooling"), (int)pooling);
                SetOptional(serialized.FindProperty("m_ProjectBackend"), (int)UIBackendKind.UGUI);
                SerializedProperty categories = serialized.FindProperty("m_CategoryDefaults");
                categories.arraySize = 1;
                SerializedProperty dialog = categories.GetArrayElementAtIndex(0);
                dialog.FindPropertyRelative("m_Category").intValue = (int)UICategory.Dialog;
                SetOptional(dialog.FindPropertyRelative("m_Backend"), (int)UIBackendKind.Toolkit);
            });

            Theme = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(HybridVerificationBaker.SampleFolder + "/VerificationTheme.tss");
            Uxml = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(HybridVerificationBaker.SampleFolder + "/ConfirmView.uxml");
            Template = HybridVerificationBaker.BuildUGUIView("ConfirmTemplate", m_Templates.transform);

            GameObject rootObject = new GameObject("HybridUIRoot");
            Root = rootObject.AddComponent<HybridUIRoot>();
            TestAssetScope.Edit(Root, serialized => serialized.FindProperty("m_Settings").objectReferenceValue = Settings);
            UGUIRoot = UGUIBackendBaker.Bake(Root, false);
            ToolkitRoot = ToolkitBackendBaker.Bake(Root, CreatePanelSettings, false);
            ScreenDefinition = Definition(HybridVerificationPanel.ScreenId, UICategory.Screen);
            DialogDefinition = Definition(HybridVerificationPanel.DialogId, UICategory.Dialog);
        }

        public HybridUIRoot Root { get; }

        public UGUIBackendRoot UGUIRoot { get; }

        public ToolkitBackendRoot ToolkitRoot { get; }

        public HybridUISettings Settings { get; }

        public ThemeStyleSheet Theme { get; }

        public VisualTreeAsset Uxml { get; }

        public GameObject Template { get; }

        public UIDefinition ScreenDefinition { get; }

        public UIDefinition DialogDefinition { get; }

        public List<ConfirmController> Created { get; } = new List<ConfirmController>();

        public UGUIBackend UGUI
        {
            get
            {
                return UGUIRoot.GetOrCreateBackend();
            }
        }

        public ToolkitBackend Toolkit
        {
            get
            {
                return ToolkitRoot.GetOrCreateBackend();
            }
        }

        public IHybridUI Initialize(bool installUGUI = true, bool installToolkit = true)
        {
            List<IUIBackend> backends = new List<IUIBackend>();
            if (installUGUI)
            {
                backends.Add(UGUIRoot.Backend);
            }

            if (installToolkit)
            {
                backends.Add(ToolkitRoot.Backend);
            }

            UIRegistry registry = m_Assets.Registry(ScreenDefinition, DialogDefinition);
            TestAssetScope.Edit(Root, serialized => serialized.FindProperty("m_Registry").objectReferenceValue = registry);
            return Root.Initialize(Register, backends);
        }

        public UIDocument ToolkitLayer(string id)
        {
            return ToolkitRoot.transform.Find("Layer " + id).GetComponent<UIDocument>();
        }

        // The root may already have been destroyed by the test.
        public void Dispose()
        {
            if (Root != null)
            {
                Root.ShutdownAsync();
                Object.DestroyImmediate(Root.gameObject);
            }

            Object.DestroyImmediate(m_Templates);
            foreach (PanelSettings panelSettings in m_PanelSettings)
            {
                Object.DestroyImmediate(panelSettings);
            }

            m_Assets.Dispose();
        }

        private void Register(UICatalog catalog)
        {
            catalog.Screen<VerificationScreen, string, bool>(HybridVerificationPanel.ScreenId, () => Track(new VerificationScreen()))
                .WithUGUIView<ConfirmViewUGUI>()
                .WithToolkitView(() => new ConfirmViewToolkit());
            catalog.Dialog<VerificationDialog, string, bool>(HybridVerificationPanel.DialogId, () => Track(new VerificationDialog()))
                .WithUGUIView<ConfirmViewUGUI>()
                .WithToolkitView(() => new ConfirmViewToolkit());
        }

        private TController Track<TController>(TController controller)
            where TController : ConfirmController
        {
            Created.Add(controller);
            return controller;
        }

        private UIDefinition Definition(string id, UICategory category)
        {
            UIDefinition definition = m_Assets.Definition(id, category, UIBackendKind.UGUI, UIBackendKind.Toolkit);
            TestAssetScope.SetViewAsset(definition, 0, Template);
            TestAssetScope.SetViewAsset(definition, 1, Uxml);
            return definition;
        }

        private PanelSettings CreatePanelSettings(LayerDefinition layer)
        {
            PanelSettings panelSettings = ScriptableObject.CreateInstance<PanelSettings>();
            panelSettings.name = "HybridPanel_" + layer.Id.Value;
            panelSettings.themeStyleSheet = Theme;
            m_PanelSettings.Add(panelSettings);
            return panelSettings;
        }

        private static void SetOptional(SerializedProperty optional, int value)
        {
            optional.FindPropertyRelative("m_HasValue").boolValue = true;
            optional.FindPropertyRelative("m_Value").intValue = value;
        }
    }
}
