using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;

namespace HybridUI.Tests
{
    // Enforces the folder boundaries of ADR-0008 (no asmdefs, so the compiler cannot) and the
    // no-reflection / no-Find rules from DEVELOPMENT_STANDARDS.md.
    public sealed class SourceRuleTests
    {
        private readonly Regex m_UGUI = new Regex(@"\bUnityEngine\.UI\b");
        private readonly Regex m_Toolkit = new Regex(@"\bUnityEngine\.UIElements\b");
        private readonly Regex m_TextMeshPro = new Regex(@"\bTMPro\b");
        private readonly Regex m_InputSystem = new Regex(@"\bUnityEngine\.InputSystem\b");
        private readonly Regex m_Editor = new Regex(@"\bUnityEditor\b");
        private readonly Regex m_Reflection = new Regex(@"\bType\.GetType\s*\(|\bActivator\.|\bAssembly\.Load");
        private readonly Regex m_Find = new Regex(
            @"\b(GameObject\.Find|FindObjectOfType|FindObjectsOfType|FindFirstObjectByType|FindAnyObjectByType|FindObjectsByType|FindWithTag|FindGameObjectsWithTag)\b");

        private string m_Root;

        [OneTimeSetUp]
        public void LocateSources()
        {
            m_Root = Path.Combine(Application.dataPath, "HybridUI").Replace('\\', '/');
            Assert.That(Directory.Exists(m_Root), Is.True, "Missing folder " + m_Root);
        }

        [Test]
        public void HybridUI_ContainsNoAssemblyDefinitions()
        {
            string[] definitions = Directory.GetFiles(m_Root, "*.asmdef", SearchOption.AllDirectories);
            string[] references = Directory.GetFiles(m_Root, "*.asmref", SearchOption.AllDirectories);

            Assert.That(definitions, Is.Empty);
            Assert.That(references, Is.Empty);
        }

        [Test]
        public void Core_UsesNoBackendInputOrEditorCode()
        {
            AssertFolder("Core", m_UGUI, m_Toolkit, m_TextMeshPro, m_InputSystem, m_Editor);
        }

        [Test]
        public void UGUIBackend_UsesNoToolkitOrEditorCode()
        {
            AssertFolder("UGUI", m_Toolkit, m_Editor);
        }

        [Test]
        public void ToolkitBackend_UsesNoUGUIOrEditorCode()
        {
            AssertFolder("Toolkit", m_UGUI, m_TextMeshPro, m_Editor);
        }

        [Test]
        public void RuntimeCode_UsesNoReflectionOrFind()
        {
            AssertFolder("Core", m_Reflection, m_Find);
            AssertFolder("UGUI", m_Reflection, m_Find);
            AssertFolder("Toolkit", m_Reflection, m_Find);
        }

        [Test]
        public void Rules_DetectViolations()
        {
            string sample = "using UnityEngine.UI;\nvar view = Activator.CreateInstance(type);\nGameObject.Find(\"Root\");";

            Assert.That(SourceScanner.FindViolations(sample, new[] { m_UGUI }), Has.Count.EqualTo(1));
            Assert.That(SourceScanner.FindViolations(sample, new[] { m_Reflection }), Has.Count.EqualTo(1));
            Assert.That(SourceScanner.FindViolations(sample, new[] { m_Find }), Has.Count.EqualTo(1));
            Assert.That(SourceScanner.FindViolations("using UnityEngine.UIElements;", new[] { m_UGUI }), Is.Empty);
        }

        [Test]
        public void Rules_IgnoreComments()
        {
            string sample = "// UnityEngine.UI is not used here\n/* UnityEditor */\nclass Plain { }";

            Assert.That(SourceScanner.FindViolations(sample, new[] { m_UGUI, m_Editor }), Is.Empty);
        }

        private void AssertFolder(string folder, params Regex[] forbidden)
        {
            string folderPath = Path.Combine(m_Root, folder);
            List<string> problems = new List<string>();
            foreach (string path in SourceScanner.SourceFiles(folderPath))
            {
                string relativePath = path.Substring(m_Root.Length + 1);
                if (SourceScanner.IsEditorPath(relativePath))
                {
                    continue;
                }

                foreach (string violation in SourceScanner.FindViolations(File.ReadAllText(path), forbidden))
                {
                    problems.Add(relativePath + ": " + violation);
                }
            }

            Assert.That(problems, Is.Empty, string.Join("\n", problems));
        }
    }
}
