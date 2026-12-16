using System;
using System.Collections.Generic;
using HybridUI.Core;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace HybridUI.Tests
{
    // Creates in-memory definitions and registries for tests (no asset files) and destroys them on Dispose.
    // Serialized fields are set through SerializedObject, so production types need no test-only setters.
    internal sealed class TestAssetScope : IDisposable
    {
        private readonly List<Object> m_Created = new List<Object>();

        public UIDefinition Definition(string id, UICategory category, params UIBackendKind[] backends)
        {
            UIDefinition definition = Track(ScriptableObject.CreateInstance<UIDefinition>());
            definition.name = "Definition_" + id;
            SerializedObject serialized = new SerializedObject(definition);
            serialized.FindProperty("m_Id").stringValue = id;
            serialized.FindProperty("m_Category").enumValueIndex = (int)category;
            SerializedProperty views = serialized.FindProperty("m_Views");
            views.arraySize = backends.Length;
            for (int viewIndex = 0; viewIndex < backends.Length; viewIndex++)
            {
                SerializedProperty view = views.GetArrayElementAtIndex(viewIndex);
                view.FindPropertyRelative("m_Backend").enumValueIndex = (int)backends[viewIndex];
                view.FindPropertyRelative("m_Asset").objectReferenceValue = ViewAsset();
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
            return definition;
        }

        public static void SetViewAsset(UIDefinition definition, int viewIndex, Object asset)
        {
            SerializedObject serialized = new SerializedObject(definition);
            serialized.FindProperty("m_Views").GetArrayElementAtIndex(viewIndex).FindPropertyRelative("m_Asset").objectReferenceValue = asset;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        public void ClearViewAsset(UIDefinition definition, int viewIndex)
        {
            SerializedObject serialized = new SerializedObject(definition);
            serialized.FindProperty("m_Views").GetArrayElementAtIndex(viewIndex).FindPropertyRelative("m_Asset").objectReferenceValue = null;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        public UIRegistry Registry(params UIDefinition[] definitions)
        {
            UIRegistry registry = Track(ScriptableObject.CreateInstance<UIRegistry>());
            registry.name = "TestRegistry";
            SerializedObject serialized = new SerializedObject(registry);
            SerializedProperty entries = serialized.FindProperty("m_Definitions");
            entries.arraySize = definitions.Length;
            for (int entryIndex = 0; entryIndex < definitions.Length; entryIndex++)
            {
                entries.GetArrayElementAtIndex(entryIndex).objectReferenceValue = definitions[entryIndex];
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
            return registry;
        }

        public HybridUISettings Settings()
        {
            HybridUISettings settings = Track(ScriptableObject.CreateInstance<HybridUISettings>());
            settings.name = "TestSettings";
            return settings;
        }

        public UIProfile Profile()
        {
            UIProfile profile = Track(ScriptableObject.CreateInstance<UIProfile>());
            profile.name = "TestProfile";
            return profile;
        }

        // Edits private serialized fields the way the Inspector would.
        public static void Edit(Object target, Action<SerializedObject> edit)
        {
            SerializedObject serialized = new SerializedObject(target);
            edit(serialized);
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void SetOptional(SerializedProperty optional, int enumIndex)
        {
            optional.FindPropertyRelative("m_HasValue").boolValue = true;
            optional.FindPropertyRelative("m_Value").enumValueIndex = enumIndex;
        }

        public static void SetEnumList(SerializedProperty list, params int[] enumIndices)
        {
            list.arraySize = enumIndices.Length;
            for (int itemIndex = 0; itemIndex < enumIndices.Length; itemIndex++)
            {
                list.GetArrayElementAtIndex(itemIndex).enumValueIndex = enumIndices[itemIndex];
            }
        }

        public static void SetStringList(SerializedProperty list, params string[] values)
        {
            list.arraySize = values.Length;
            for (int itemIndex = 0; itemIndex < values.Length; itemIndex++)
            {
                list.GetArrayElementAtIndex(itemIndex).stringValue = values[itemIndex];
            }
        }

        public void Dispose()
        {
            foreach (Object created in m_Created)
            {
                Object.DestroyImmediate(created);
            }

            m_Created.Clear();
        }

        // Stand-in for a prefab or VisualTreeAsset; the catalog only checks that an asset is assigned.
        private Object ViewAsset()
        {
            TextAsset asset = Track(new TextAsset("view"));
            asset.name = "TestViewAsset";
            return asset;
        }

        private T Track<T>(T created) where T : Object
        {
            m_Created.Add(created);
            return created;
        }
    }
}
