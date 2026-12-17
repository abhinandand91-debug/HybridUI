using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using HybridUI.Core;
using HybridUI.Samples;
using NUnit.Framework;
using Unity.Profiling;
using Unity.Profiling.LowLevel.Unsafe;
using UnityEngine;
using UnityEngine.TestTools;

namespace HybridUI.Tests
{
    // Baseline measurement, not a pass/fail check: 20 open/close cycles of the sample screen on each backend, with
    // profiler counters summed per frame. Explicit, so normal runs skip it. Run with -testCategory Baseline.
    [Explicit]
    [Category("Baseline")]
    public sealed class ProfilerBaselineTests
    {
        private const int Cycles = 20;
        private const float MaxSeconds = 5f;
        private const string LogPrefix = "[HybridUI baseline]";
        private const int IdleFrames = 1000;

        private static readonly string[] s_FixedCounters =
        {
            "GC Allocated In Frame",
            "GC Allocation In Frame Count",
            "Main Thread",
            "Draw Calls Count",
            "SetPass Calls Count",
            "Batches Count",
        };

        private static readonly string[] s_MarkerKeywords = { "Canvas.", "UIR.", "UIElements", "Layout", "Repaint" };

        [UnityTest]
        public IEnumerator TwentyOpenCloseCycles_EachBackend()
        {
            yield return new EnterPlayMode();
            yield return MeasureBoth();
            yield return new ExitPlayMode();
        }

        private static IEnumerator MeasureBoth()
        {
            List<string> names = RecorderNames();
            Debug.Log(LogPrefix + " Unity " + Application.unityVersion + ", " + SystemInfo.graphicsDeviceType + ", " + SystemInfo.operatingSystem);
            Debug.Log(LogPrefix + " recorders: " + string.Join(", ", names));
            for (int backendIndex = 0; backendIndex < 2; backendIndex++)
            {
                yield return MeasureBackend(backendIndex == 0, names);
            }
        }

        private static IEnumerator MeasureBackend(bool useUGUI, List<string> names)
        {
            using (HybridTestRig rig = new HybridTestRig(true, PoolingPolicy.CacheOne))
            {
                IHybridUI ui = rig.Initialize(useUGUI, !useUGUI);
                // Control sample: the same rig with nothing open, to separate Editor per-frame cost from the UI's.
                Dictionary<string, long> idle = new Dictionary<string, long>();
                int[] idleFrameCount = new int[1];
                yield return Idle(names, idle, idleFrameCount);

                // One warm-up cycle so the first instantiation is reported apart from the steady state.
                Dictionary<string, long> warmUp = new Dictionary<string, long>();
                int[] warmUpFrameCount = new int[1];
                yield return Cycle(ui, names, warmUp, warmUpFrameCount);

                Dictionary<string, long> totals = new Dictionary<string, long>();
                int[] frameCount = new int[1];
                for (int cycleIndex = 0; cycleIndex < Cycles; cycleIndex++)
                {
                    yield return Cycle(ui, names, totals, frameCount);
                }

                string backend = useUGUI ? "uGUI" : "UI Toolkit";
                Report(backend + " idle, nothing open", idle, 1, idleFrameCount[0]);
                Report(backend + " warm-up cycle", warmUp, 1, warmUpFrameCount[0]);
                Report(backend + " " + Cycles + " cycles", totals, Cycles, frameCount[0]);
            }
        }

        private static IEnumerator Cycle(IHybridUI ui, List<string> names, Dictionary<string, long> totals, int[] frameCount)
        {
            List<ProfilerRecorder> recorders = StartRecorders(names);
            try
            {
                UIHandle<bool> handle = ui.Open<VerificationScreen, string, bool>("baseline");
                yield return Sample(() => handle.Presented.IsCompleted, recorders, names, totals, frameCount);
                handle.Dismiss();
                yield return Sample(() => handle.Result.IsCompleted, recorders, names, totals, frameCount);
            }
            finally
            {
                foreach (ProfilerRecorder recorder in recorders)
                {
                    recorder.Dispose();
                }
            }
        }

        // Adds each recorder's last-frame value every frame until the condition holds, then one more frame.
        private static IEnumerator Sample(Func<bool> condition, List<ProfilerRecorder> recorders, List<string> names, Dictionary<string, long> totals, int[] frameCount)
        {
            float deadline = Time.realtimeSinceStartup + MaxSeconds;
            bool done = false;
            while (!done)
            {
                done = condition() || Time.realtimeSinceStartup >= deadline;
                yield return null;
                frameCount[0]++;
                for (int recorderIndex = 0; recorderIndex < recorders.Count; recorderIndex++)
                {
                    Add(totals, names[recorderIndex], recorders[recorderIndex].LastValue);
                }
            }

            Assert.That(condition(), Is.True, "condition not met within " + MaxSeconds + " s");
        }

        private static IEnumerator Idle(List<string> names, Dictionary<string, long> totals, int[] frameCount)
        {
            List<ProfilerRecorder> recorders = StartRecorders(names);
            try
            {
                int target = IdleFrames;
                yield return Sample(() => frameCount[0] >= target, recorders, names, totals, frameCount);
            }
            finally
            {
                foreach (ProfilerRecorder recorder in recorders)
                {
                    recorder.Dispose();
                }
            }
        }

        private static List<ProfilerRecorder> StartRecorders(List<string> names)
        {
            List<ProfilerRecorder> recorders = new List<ProfilerRecorder>();
            foreach (string name in names)
            {
                recorders.Add(ProfilerRecorder.StartNew(Category(name), name));
            }

            return recorders;
        }

        // The fixed counters, plus every available marker whose name contains a UI keyword (found, not guessed).
        private static List<string> RecorderNames()
        {
            List<string> names = new List<string>(s_FixedCounters);
            List<ProfilerRecorderHandle> handles = new List<ProfilerRecorderHandle>();
            ProfilerRecorderHandle.GetAvailable(handles);
            SortedSet<string> found = new SortedSet<string>();
            foreach (ProfilerRecorderHandle handle in handles)
            {
                ProfilerRecorderDescription description = ProfilerRecorderHandle.GetDescription(handle);
                if (MatchesKeyword(description.Name) && !names.Contains(description.Name))
                {
                    found.Add(description.Name);
                }
            }

            names.AddRange(found);
            return names;
        }

        private static ProfilerCategory Category(string name)
        {
            List<ProfilerRecorderHandle> handles = new List<ProfilerRecorderHandle>();
            ProfilerRecorderHandle.GetAvailable(handles);
            foreach (ProfilerRecorderHandle handle in handles)
            {
                ProfilerRecorderDescription description = ProfilerRecorderHandle.GetDescription(handle);
                if (description.Name == name)
                {
                    return description.Category;
                }
            }

            return ProfilerCategory.Internal;
        }

        private static bool MatchesKeyword(string name)
        {
            foreach (string keyword in s_MarkerKeywords)
            {
                if (name.Contains(keyword))
                {
                    return true;
                }
            }

            return false;
        }

        private static void Add(Dictionary<string, long> totals, string name, long value)
        {
            totals.TryGetValue(name, out long current);
            totals[name] = current + value;
        }

        // Reports only non-zero totals: a zero means nothing was recorded, not that the cost is zero.
        private static void Report(string title, Dictionary<string, long> totals, int cycles, int frames)
        {
            StringBuilder builder = new StringBuilder(LogPrefix + " " + title + ", " + frames + " frames");
            foreach (KeyValuePair<string, long> entry in totals)
            {
                if (entry.Value != 0)
                {
                    builder.Append("\n  " + entry.Key + ": total " + entry.Value + ", per cycle " + (entry.Value / (double)cycles).ToString("0.##") + ", per frame " + (entry.Value / (double)frames).ToString("0.##"));
                }
            }

            Debug.Log(builder.ToString());
        }
    }
}
