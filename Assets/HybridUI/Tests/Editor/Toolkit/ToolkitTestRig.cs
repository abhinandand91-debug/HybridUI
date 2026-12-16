using System;
using System.Collections.Generic;
using HybridUI.Core;
using HybridUI.Editor;
using HybridUI.Toolkit;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace HybridUI.Tests
{
    // A real UI Toolkit setup for tests, with only the Toolkit backend installed: a HybridUIRoot with baked Toolkit
    // layers whose PanelSettings are in-memory copies using the test theme. Destroys everything on Dispose.
    internal sealed class ToolkitTestRig : IDisposable
    {
        public const string Folder = "Assets/HybridUI/Tests/Editor/Toolkit/";

        private readonly TestAssetScope m_Assets = new TestAssetScope();
        private readonly List<PanelSettings> m_PanelSettings = new List<PanelSettings>();

        public ToolkitTestRig(bool fade = false)
        {
            Settings = m_Assets.Settings();
            if (fade)
            {
                TestAssetScope.Edit(Settings, serialized =>
                {
                    TestAssetScope.SetStringList(serialized.FindProperty("m_Transitions"), "fade");
                    serialized.FindProperty("m_ProjectTransition").stringValue = "fade";
                });
            }

            Theme = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(Folder + "TestTheme.tss");
            ViewAsset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(Folder + "TestToolkitView.uxml");
            GameObject rootObject = new GameObject("HybridUIRoot");
            Root = rootObject.AddComponent<HybridUIRoot>();
            TestAssetScope.Edit(Root, serialized => serialized.FindProperty("m_Settings").objectReferenceValue = Settings);
            BackendRoot = ToolkitBackendBaker.Bake(Root, CreatePanelSettings, false);
        }

        public HybridUIRoot Root { get; }

        public ToolkitBackendRoot BackendRoot { get; }

        public HybridUISettings Settings { get; }

        public ThemeStyleSheet Theme { get; }

        public VisualTreeAsset ViewAsset { get; }

        public IReadOnlyList<PanelSettings> PanelSettings
        {
            get
            {
                return m_PanelSettings;
            }
        }

        public ToolkitBackend Backend
        {
            get
            {
                return BackendRoot.GetOrCreateBackend();
            }
        }

        public TestAssetScope Assets
        {
            get
            {
                return m_Assets;
            }
        }

        public UIDocument Layer(string id)
        {
            Transform layer = BackendRoot.transform.Find("Layer " + id);
            if (layer == null)
            {
                throw new InvalidOperationException("No Toolkit layer '" + id + "'.");
            }

            return layer.GetComponent<UIDocument>();
        }

        public UIDefinition Definition(string id, UICategory category)
        {
            UIDefinition definition = m_Assets.Definition(id, category, UIBackendKind.Toolkit);
            TestAssetScope.SetViewAsset(definition, 0, ViewAsset);
            return definition;
        }

        public IHybridUI Initialize(Action<UICatalog> register, params UIDefinition[] definitions)
        {
            UIRegistry registry = m_Assets.Registry(definitions);
            TestAssetScope.Edit(Root, serialized => serialized.FindProperty("m_Registry").objectReferenceValue = registry);
            return Root.Initialize(register, new[] { BackendRoot.Backend });
        }

        // The root may already have been destroyed by the test.
        public void Dispose()
        {
            if (Root != null)
            {
                Root.ShutdownAsync();
                Object.DestroyImmediate(Root.gameObject);
            }

            foreach (PanelSettings panelSettings in m_PanelSettings)
            {
                Object.DestroyImmediate(panelSettings);
            }

            m_Assets.Dispose();
        }

        private PanelSettings CreatePanelSettings(LayerDefinition layer)
        {
            PanelSettings panelSettings = ScriptableObject.CreateInstance<PanelSettings>();
            panelSettings.name = "TestPanel_" + layer.Id.Value;
            panelSettings.themeStyleSheet = Theme;
            m_PanelSettings.Add(panelSettings);
            return panelSettings;
        }
    }
}
