using System;
using System.Collections.Generic;
using HybridUI.Core;
using NUnit.Framework;

namespace HybridUI.Tests
{
    public sealed class UITransitionTableTests
    {
        // Enabled through Phase 2: the Phase 1 table plus Hidden → Showing (navigation history).
        private static readonly UIState[,] s_EnabledPairs =
        {
            { UIState.Created, UIState.Loading },
            { UIState.Created, UIState.Destroyed },
            { UIState.Loading, UIState.Showing },
            { UIState.Loading, UIState.Destroyed },
            { UIState.Showing, UIState.Visible },
            { UIState.Showing, UIState.Hiding },
            { UIState.Showing, UIState.Destroyed },
            { UIState.Visible, UIState.Hiding },
            { UIState.Visible, UIState.Destroyed },
            { UIState.Hiding, UIState.Hidden },
            { UIState.Hiding, UIState.Destroyed },
            { UIState.Hidden, UIState.Destroyed },
            { UIState.Hidden, UIState.Showing },
        };

        [Test]
        public void EnabledPairs_AreExactlyThePhase1TablePlusHistoryReshow()
        {
            HashSet<string> expected = new HashSet<string>();
            for (int pairIndex = 0; pairIndex < s_EnabledPairs.GetLength(0); pairIndex++)
            {
                expected.Add(s_EnabledPairs[pairIndex, 0] + ">" + s_EnabledPairs[pairIndex, 1]);
            }

            foreach (UIState from in Enum.GetValues(typeof(UIState)))
            {
                foreach (UIState to in Enum.GetValues(typeof(UIState)))
                {
                    bool shouldBeEnabled = expected.Contains(from + ">" + to);
                    Assert.That(UITransitionTable.IsEnabled(from, to), Is.EqualTo(shouldBeEnabled), from + " -> " + to);
                }
            }
        }

        [TestCase(UIState.Visible, UIState.Covered, 3)]
        [TestCase(UIState.Visible, UIState.Suspending, 3)]
        [TestCase(UIState.Suspended, UIState.Resuming, 3)]
        [TestCase(UIState.Resuming, UIState.Visible, 3)]
        [TestCase(UIState.Covered, UIState.Destroyed, 3)]
        public void LaterPhasePairs_NameTheirPhase(UIState from, UIState to, int phase)
        {
            Assert.That(UITransitionTable.PhaseOf(from, to), Is.EqualTo(phase));
            Assert.That(UITransitionTable.IsEnabled(from, to), Is.False);
        }

        [Test]
        public void HistoryReshow_IsPhase2AndEnabled()
        {
            Assert.That(UITransitionTable.PhaseOf(UIState.Hidden, UIState.Showing), Is.EqualTo(2));
            Assert.That(UITransitionTable.IsEnabled(UIState.Hidden, UIState.Showing), Is.True);
        }

        [Test]
        public void Destroyed_HasNoExits()
        {
            foreach (UIState to in Enum.GetValues(typeof(UIState)))
            {
                Assert.That(UITransitionTable.PhaseOf(UIState.Destroyed, to), Is.EqualTo(UITransitionTable.NotAllowed));
            }
        }
    }
}
