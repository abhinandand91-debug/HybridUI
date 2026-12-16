using System;
using UnityEngine;

namespace HybridUI.Core
{
    // One layer in HybridUISettings: its id and draw order.
    [Serializable]
    public struct LayerDefinition
    {
        [SerializeField] private string m_Id;
        [SerializeField] private int m_Order;

        public LayerDefinition(string id, int order)
        {
            m_Id = id;
            m_Order = order;
        }

        public LayerId Id
        {
            get
            {
                return new LayerId(m_Id);
            }
        }

        public RenderOrder Order
        {
            get
            {
                return new RenderOrder(m_Order);
            }
        }
    }
}
