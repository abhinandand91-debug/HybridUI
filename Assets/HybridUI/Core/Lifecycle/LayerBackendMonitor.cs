using System.Collections.Generic;
using UnityEngine;

namespace HybridUI.Core
{
    // Counts shown views per layer and backend. uGUI canvases and UI Toolkit panels are ordered by layer only
    // (ADR-0009), so when both backends have views shown in one layer at once their relative draw and input order is
    // undefined: warn once per layer. A view counts from its show until its hide starts (ADR-0010: history screens
    // and fading-out views do not count).
    internal sealed class LayerBackendMonitor
    {
        private const int BackendCount = 2;
        private readonly Dictionary<LayerId, int[]> m_Shown = new Dictionary<LayerId, int[]>();
        private readonly HashSet<LayerId> m_Warned = new HashSet<LayerId>();

        public bool HasWarned(LayerId layer)
        {
            return m_Warned.Contains(layer);
        }

        public void Shown(LayerId layer, UIBackendKind backend)
        {
            if (!m_Shown.TryGetValue(layer, out int[] counts))
            {
                counts = new int[BackendCount];
                m_Shown.Add(layer, counts);
            }

            counts[(int)backend]++;
            if (counts[0] > 0 && counts[1] > 0 && m_Warned.Add(layer))
            {
                Debug.LogWarning("HybridUI layer '" + layer + "' has uGUI and UI Toolkit views shown at once; their relative draw and input order is not defined. Give each backend's UI its own layer (ADR-0009).");
            }
        }

        public void Hidden(LayerId layer, UIBackendKind backend)
        {
            if (m_Shown.TryGetValue(layer, out int[] counts) && counts[(int)backend] > 0)
            {
                counts[(int)backend]--;
            }
        }
    }
}
