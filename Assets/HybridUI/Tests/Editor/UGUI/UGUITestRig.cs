using System;
using HybridUI.Core;
using HybridUI.Editor;
using HybridUI.Tests.Fixtures;
using HybridUI.UGUI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace HybridUI.Tests
{
    // A real uGUI setup for tests: a HybridUIRoot with baked uGUI layers, and view templates (inactive scene objects
    // used as prefabs). Destroys everything on Dispose.
    internal sealed class UGUITestRig : IDisposable
    {
        private readonly TestAssetScope m_Assets = new TestAssetScope();
        private readonly GameObject m_Templates;

        public UGUITestRig(bool fade = false)
        {
            m_Templates = new GameObject("Templates");
            m_Templates.SetActive(false);
            Settings = m_Assets.Settings();
            if (fade)
            {
                TestAssetScope.Edit(Settings, serialized =>
                {
                    TestAssetScope.SetStringList(serialized.FindProperty("m_Transitions"), "fade");
                    serialized.FindProperty("m_ProjectTransition").stringValue = "fade";
                });
            }

            GameObject rootObject = new GameObject("HybridUIRoot");
            Root = rootObject.AddComponent<HybridUIRoot>();
            TestAssetScope.Edit(Root, serialized => serialized.FindProperty("m_Settings").objectReferenceValue = Settings);
            BackendRoot = UGUIBackendBaker.Bake(Root, false);
        }

        public HybridUIRoot Root { get; }

        public UGUIBackendRoot BackendRoot { get; }

        public HybridUISettings Settings { get; }

        public UGUIBackend Backend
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

        // Inactive parent of the view templates.
        public Transform Templates
        {
            get
            {
                return m_Templates.transform;
            }
        }

        public Transform Pool
        {
            get
            {
                return FindChild(BackendRoot.transform, "Pool");
            }
        }

        public Canvas Layer(string id)
        {
            return FindChild(BackendRoot.transform, "Layer " + id).GetComponent<Canvas>();
        }

        // A view template with one full-screen button.
        public GameObject Template(string templateName)
        {
            GameObject template = new GameObject(templateName, typeof(RectTransform));
            template.transform.SetParent(m_Templates.transform, false);
            TestUGUIView view = template.AddComponent<TestUGUIView>();
            GameObject buttonObject = new GameObject("Button", typeof(RectTransform), typeof(Image), typeof(Button));
            RectTransform buttonRect = (RectTransform)buttonObject.transform;
            buttonRect.SetParent(template.transform, false);
            buttonRect.anchorMin = Vector2.zero;
            buttonRect.anchorMax = Vector2.one;
            buttonRect.offsetMin = Vector2.zero;
            buttonRect.offsetMax = Vector2.zero;
            TestAssetScope.Edit(view, serialized => serialized.FindProperty("m_Button").objectReferenceValue = buttonObject.GetComponent<Button>());
            return template;
        }

        public UIDefinition Definition(string id, UICategory category, GameObject template)
        {
            UIDefinition definition = m_Assets.Definition(id, category, UIBackendKind.UGUI);
            TestAssetScope.SetViewAsset(definition, 0, template);
            return definition;
        }

        public IHybridUI Initialize(Action<UICatalog> register, params UIDefinition[] definitions)
        {
            UIRegistry registry = m_Assets.Registry(definitions);
            TestAssetScope.Edit(Root, serialized => serialized.FindProperty("m_Registry").objectReferenceValue = registry);
            return Root.Initialize(register, new[] { BackendRoot.Backend });
        }

        // The root may already have been destroyed by the test (root-destruction tests).
        public void Dispose()
        {
            if (Root != null)
            {
                Root.ShutdownAsync();
                Object.DestroyImmediate(Root.gameObject);
            }

            Object.DestroyImmediate(m_Templates);
            m_Assets.Dispose();
        }

        private static Transform FindChild(Transform parent, string childName)
        {
            for (int childIndex = 0; childIndex < parent.childCount; childIndex++)
            {
                if (parent.GetChild(childIndex).name == childName)
                {
                    return parent.GetChild(childIndex);
                }
            }

            throw new InvalidOperationException("No child '" + childName + "' under " + parent.name);
        }
    }
}
