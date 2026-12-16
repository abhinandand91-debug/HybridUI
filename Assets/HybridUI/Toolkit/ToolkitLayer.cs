using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace HybridUI.Toolkit
{
    // One baked layer: its id from HybridUISettings and its UIDocument, whose PanelSettings sort by the layer order.
    [Serializable]
    public struct ToolkitLayer
    {
        [SerializeField] private string m_Id;
        [SerializeField] private UIDocument m_Document;

        public ToolkitLayer(string id, UIDocument document)
        {
            m_Id = id;
            m_Document = document;
        }

        public string Id
        {
            get
            {
                return m_Id;
            }
        }

        public UIDocument Document
        {
            get
            {
                return m_Document;
            }
        }
    }
}
