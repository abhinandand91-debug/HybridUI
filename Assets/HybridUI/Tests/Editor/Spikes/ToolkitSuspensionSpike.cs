using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityEngine.UI;
using UnityEngine.UIElements;
using Image = UnityEngine.UI.Image;
using Toggle = UnityEngine.UIElements.Toggle;
using Object = UnityEngine.Object;

namespace HybridUI.Tests
{
    // Step 7a spike (ADR-0005): how UI Toolkit hiding mechanisms affect element state, layout, picking, CPU markers
    // and allocations, and how uGUI Canvas and Toolkit panel sort orders interleave for input. Results are logged as
    // "SPIKE|<case>|<metric>|<value>" and collected into Documentation/Technical/SPIKE_TOOLKIT_SUSPENSION.md.
    // Explicit: run with -testFilter HybridUI.Tests.ToolkitSuspensionSpike. Draw calls are not measurable in batchmode.
    [Explicit("Step 7a measurement spike; run on purpose")]
    [Category("Spike")]
    public sealed class ToolkitSuspensionSpike
    {
        private const string Folder = "Assets/HybridUI/Tests/Editor/Spikes/";
        private const int BusyLabels = 300;
        private const int MeasuredFrames = 30;

        [UnityTest]
        public IEnumerator DisplayNone()
        {
            yield return new EnterPlayMode();
            yield return Measure("display-none", new DisplayNoneMechanism());
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator VisibleFalse()
        {
            yield return new EnterPlayMode();
            yield return Measure("visible-false", new VisibleMechanism());
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator UIDocumentDisabled()
        {
            yield return new EnterPlayMode();
            yield return Measure("uidocument-disabled", new DocumentMechanism());
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator RemoveFromHierarchy()
        {
            yield return new EnterPlayMode();
            yield return Measure("remove-from-hierarchy", new DetachMechanism());
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator SeparatePanelDisplayNone()
        {
            yield return new EnterPlayMode();
            yield return Measure("separate-panel-display-none", new DisplayNoneMechanism(), true);
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator CanvasAndPanelInputOrder()
        {
            yield return new EnterPlayMode();
            yield return InputOrder();
            yield return new ExitPlayMode();
        }

        private static IEnumerator Measure(string caseName, Mechanism mechanism, bool separatePanel = false)
        {
            Log(caseName, "unity", Application.unityVersion);
            Rig rig = new Rig(separatePanel);
            yield return Frames(3);
            View view = rig.FindView();
            view.SetState();
            yield return Frames(3);
            Rect bound = view.Text.worldBound;
            Vector2 probe = bound.center;
            Log(caseName, "visible.pick", Name(rig.ViewDocument.rootVisualElement.panel.Pick(probe)));

            long allocBefore = GC.GetAllocatedBytesForCurrentThread();
            mechanism.Hide(rig, view);
            Log(caseName, "hide.alloc.bytes", (GC.GetAllocatedBytesForCurrentThread() - allocBefore).ToString(CultureInfo.InvariantCulture));
            yield return Frames(3);
            Log(caseName, "hidden.text.worldBound", view.Text.worldBound.ToString());
            Log(caseName, "hidden.text.resolvedWidth", view.Text.resolvedStyle.width.ToString(CultureInfo.InvariantCulture));
            VisualElement hiddenDocumentRoot = rig.ViewDocument.rootVisualElement;
            Log(caseName, "hidden.documentRootNull", (hiddenDocumentRoot == null).ToString());
            IPanel panel = hiddenDocumentRoot == null ? rig.LayerDocument.rootVisualElement.panel : hiddenDocumentRoot.panel;
            Log(caseName, "hidden.pick", panel == null ? "no panel" : Name(panel.Pick(probe)));

            yield return MeasureFrames(caseName, "hidden.busy", rig, true);
            yield return MeasureFrames(caseName, "hidden.idle", rig, false);

            allocBefore = GC.GetAllocatedBytesForCurrentThread();
            mechanism.Show(rig, view);
            Log(caseName, "show.alloc.bytes", (GC.GetAllocatedBytesForCurrentThread() - allocBefore).ToString(CultureInfo.InvariantCulture));
            yield return Frames(3);
            View after = rig.FindView();
            Log(caseName, "state.sameTextElement", (after.Text == view.Text).ToString());
            Log(caseName, "state.text", after.Text == null ? "null" : after.Text.value);
            Log(caseName, "state.toggle", after.Toggle == null ? "null" : after.Toggle.value.ToString());
            Log(caseName, "state.scrollY", after.Scroll == null ? "null" : after.Scroll.scrollOffset.y.ToString(CultureInfo.InvariantCulture));
            Log(caseName, "state.busyChildren", after.Busy == null ? "null" : after.Busy.childCount.ToString(CultureInfo.InvariantCulture));
            Log(caseName, "state.layoutSame", (after.Text != null && after.Text.worldBound == bound).ToString());

            yield return MeasureFrames(caseName, "visible.busy", rig, true);
            yield return MeasureFrames(caseName, "visible.idle", rig, false);
            rig.Destroy();
        }

        // Batchmode ProfilerRecorder captured no frames (see the spike report), so work on hidden content is measured
        // by behaviour: mesh generation (generateVisualContent) and layout (GeometryChangedEvent) of a probe element
        // that is dirtied every frame.
        private static IEnumerator MeasureFrames(string caseName, string phase, Rig rig, bool changeBusyLabels)
        {
            WorkProbe probe = rig.FindProbe();
            int repaintsBefore = WorkProbe.Repaints;
            int layoutsBefore = WorkProbe.Layouts;
            for (int frame = 0; frame < MeasuredFrames; frame++)
            {
                if (changeBusyLabels)
                {
                    rig.ChangeBusyLabels(frame);
                    if (probe != null)
                    {
                        probe.Dirty(frame);
                    }
                }

                yield return null;
            }

            Log(caseName, phase + ".meshGenerations", (WorkProbe.Repaints - repaintsBefore).ToString(CultureInfo.InvariantCulture));
            Log(caseName, phase + ".layoutChanges", (WorkProbe.Layouts - layoutsBefore).ToString(CultureInfo.InvariantCulture));
        }

        private static IEnumerator InputOrder()
        {
            GameObject eventSystem = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            Rig rig = new Rig(false);
            GameObject canvasObject = new GameObject("Canvas", typeof(Canvas), typeof(GraphicRaycaster));
            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            GameObject imageObject = new GameObject("CanvasImage", typeof(RectTransform), typeof(Image));
            RectTransform imageRect = (RectTransform)imageObject.transform;
            imageRect.SetParent(canvasObject.transform, false);
            imageRect.anchorMin = Vector2.zero;
            imageRect.anchorMax = Vector2.one;
            imageRect.offsetMin = Vector2.zero;
            imageRect.offsetMax = Vector2.zero;
            VisualElement panelBlocker = new VisualElement { name = "PanelBlocker", pickingMode = PickingMode.Position };
            panelBlocker.style.position = Position.Absolute;
            panelBlocker.style.left = 0;
            panelBlocker.style.top = 0;
            panelBlocker.style.right = 0;
            panelBlocker.style.bottom = 0;
            panelBlocker.style.backgroundColor = Color.red;
            rig.ViewDocument.rootVisualElement.Add(panelBlocker);

            int[][] orders = { new[] { 10, 20 }, new[] { 20, 10 }, new[] { 10, 10 } };
            foreach (int[] pair in orders)
            {
                canvas.sortingOrder = pair[0];
                rig.Settings.sortingOrder = pair[1];
                yield return Frames(3);
                string caseName = "input-canvas" + pair[0] + "-panel" + pair[1];
                Log(caseName, "unity", Application.unityVersion);
                Log(caseName, "raycastOrder", RaycastOrder());
            }

            Object.Destroy(canvasObject);
            Object.Destroy(eventSystem);
            rig.Destroy();
        }

        private static string RaycastOrder()
        {
            PointerEventData pointer = new PointerEventData(EventSystem.current);
            pointer.position = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
            List<RaycastResult> results = new List<RaycastResult>();
            EventSystem.current.RaycastAll(pointer, results);
            List<string> names = new List<string>();
            foreach (RaycastResult result in results)
            {
                string moduleName = result.module == null ? "?" : result.module.GetType().Name;
                names.Add(moduleName + ":" + (result.gameObject == null ? "null" : result.gameObject.name) + "(order " + result.sortingOrder + ")");
            }

            return names.Count == 0 ? "no hits" : string.Join(" > ", names);
        }

        private static IEnumerator Frames(int count)
        {
            for (int frame = 0; frame < count; frame++)
            {
                yield return null;
            }
        }

        private static string Name(VisualElement element)
        {
            if (element == null)
            {
                return "null";
            }

            return string.IsNullOrEmpty(element.name) ? element.GetType().Name : element.name;
        }

        private static void Log(string caseName, string metric, string value)
        {
            Debug.Log("SPIKE|" + caseName + "|" + metric + "|" + value);
        }

        private sealed class Rig
        {
            private readonly List<GameObject> m_Objects = new List<GameObject>();

            public Rig(bool separatePanel)
            {
                ThemeStyleSheet theme = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(Folder + "SpikeTheme.tss");
                VisualTreeAsset tree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(Folder + "SpikeView.uxml");
                Settings = CreateSettings(theme);
                LayerDocument = CreateDocument("Layer", Settings, null);
                ViewDocument = separatePanel ? CreateDocument("ViewPanel", CreateSettings(theme), tree) : CreateDocument("View", Settings, tree);
            }

            public PanelSettings Settings { get; }

            public UIDocument LayerDocument { get; }

            public UIDocument ViewDocument { get; }

            public View FindView()
            {
                return new View(ViewDocument.rootVisualElement);
            }

            public void ChangeBusyLabels(int frame)
            {
                if (ViewDocument.rootVisualElement == null)
                {
                    return;
                }

                VisualElement busy = ViewDocument.rootVisualElement.Q("busy");
                if (busy == null)
                {
                    return;
                }

                for (int labelIndex = 0; labelIndex < busy.childCount; labelIndex++)
                {
                    Label label = busy[labelIndex] as Label;
                    if (label != null)
                    {
                        label.text = frame % 2 == 0 ? "even" : "odd";
                    }
                }
            }

            public WorkProbe FindProbe()
            {
                return ViewDocument.rootVisualElement == null ? null : ViewDocument.rootVisualElement.Q<WorkProbe>();
            }

            public void Destroy()
            {
                foreach (GameObject created in m_Objects)
                {
                    Object.Destroy(created);
                }
            }

            private static PanelSettings CreateSettings(ThemeStyleSheet theme)
            {
                PanelSettings settings = ScriptableObject.CreateInstance<PanelSettings>();
                settings.themeStyleSheet = theme;
                return settings;
            }

            private UIDocument CreateDocument(string documentName, PanelSettings settings, VisualTreeAsset tree)
            {
                GameObject documentObject = new GameObject(documentName);
                m_Objects.Add(documentObject);
                UIDocument document = documentObject.AddComponent<UIDocument>();
                document.panelSettings = settings;
                document.visualTreeAsset = tree;
                return document;
            }
        }

        private sealed class View
        {
            public View(VisualElement documentRoot)
            {
                Root = documentRoot.Q("view");
                Text = documentRoot.Q<TextField>("text");
                Toggle = documentRoot.Q<Toggle>("toggle");
                Scroll = documentRoot.Q<ScrollView>("scroll");
                Busy = documentRoot.Q("busy");
            }

            public VisualElement Root { get; }

            public TextField Text { get; }

            public Toggle Toggle { get; }

            public ScrollView Scroll { get; }

            public VisualElement Busy { get; }

            public VisualElement DetachedFrom { get; set; }

            public void SetState()
            {
                Text.value = "typed";
                Toggle.value = true;
                Scroll.scrollOffset = new Vector2(0f, 300f);
                for (int labelIndex = 0; labelIndex < BusyLabels; labelIndex++)
                {
                    Busy.Add(new Label("busy " + labelIndex));
                }

                Busy.Add(new WorkProbe());
            }
        }

        // Counts mesh generations and layout changes; static counters survive the probe being rebuilt.
        private sealed class WorkProbe : VisualElement
        {
            public WorkProbe()
            {
                style.height = 10;
                style.width = 10;
                generateVisualContent += CountRepaint;
                RegisterCallback<GeometryChangedEvent>(CountLayout);
            }

            public static int Repaints { get; private set; }

            public static int Layouts { get; private set; }

            public void Dirty(int frame)
            {
                style.width = frame % 2 == 0 ? 10 : 20;
                MarkDirtyRepaint();
            }

            private static void CountRepaint(MeshGenerationContext context)
            {
                Repaints++;
            }

            private static void CountLayout(GeometryChangedEvent geometryChanged)
            {
                Layouts++;
            }
        }

        private abstract class Mechanism
        {
            public abstract void Hide(Rig rig, View view);

            public abstract void Show(Rig rig, View view);
        }

        private sealed class DisplayNoneMechanism : Mechanism
        {
            public override void Hide(Rig rig, View view)
            {
                view.Root.style.display = DisplayStyle.None;
            }

            public override void Show(Rig rig, View view)
            {
                view.Root.style.display = DisplayStyle.Flex;
            }
        }

        private sealed class VisibleMechanism : Mechanism
        {
            public override void Hide(Rig rig, View view)
            {
                view.Root.visible = false;
            }

            public override void Show(Rig rig, View view)
            {
                view.Root.visible = true;
            }
        }

        private sealed class DocumentMechanism : Mechanism
        {
            public override void Hide(Rig rig, View view)
            {
                rig.ViewDocument.enabled = false;
            }

            public override void Show(Rig rig, View view)
            {
                rig.ViewDocument.enabled = true;
            }
        }

        private sealed class DetachMechanism : Mechanism
        {
            public override void Hide(Rig rig, View view)
            {
                view.DetachedFrom = view.Root.parent;
                view.Root.RemoveFromHierarchy();
            }

            public override void Show(Rig rig, View view)
            {
                view.DetachedFrom.Add(view.Root);
            }
        }
    }
}
