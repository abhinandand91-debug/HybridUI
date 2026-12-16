using System;
using UnityEngine;

namespace HybridUI.UGUI
{
    // One baked layer: its id from HybridUISettings and its shared screen-space Canvas.
    [Serializable]
    public struct UGUILayer
    {
        [SerializeField] private string m_Id;
        [SerializeField] private Canvas m_Canvas;

        public UGUILayer(string id, Canvas canvas)
        {
            m_Id = id;
            m_Canvas = canvas;
        }

        public string Id
        {
            get
            {
                return m_Id;
            }
        }

        public Canvas Canvas
        {
            get
            {
                return m_Canvas;
            }
        }
    }
}
