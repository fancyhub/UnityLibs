/*************************************************************************************
 * Author  : cunyu.fan
 * Time    : 2026/12/17
 * Title   : 
 * Desc    : 
*************************************************************************************/

using System.Collections.Generic;
using UnityEngine;

namespace FH.BatchUI
{
    [CreateAssetMenu(fileName = "BatchCanvasLayerConfig", menuName = "fancyhub/Batch UI/Canvas Layer Config")]
    public sealed class BatchCanvasLayerConfig : ScriptableObject
    {
        [SerializeField] private List<BatchCanvas.LayerDefinition> m_Layers = new List<BatchCanvas.LayerDefinition> { new BatchCanvas.LayerDefinition() };

        private List<BatchCanvas.LayerDefinition> m_ViewSource;
        private IReadOnlyList<BatchCanvas.LayerDefinition> m_LayerView;

        public IReadOnlyList<BatchCanvas.LayerDefinition> layers
        {
            get
            {
                if (m_Layers == null) m_Layers = new List<BatchCanvas.LayerDefinition>();
                if (m_LayerView == null || !ReferenceEquals(m_ViewSource, m_Layers))
                {
                    m_ViewSource = m_Layers;
                    m_LayerView = m_Layers.AsReadOnly();
                }
                return m_LayerView;
            }
        }

#if UNITY_EDITOR
        private int m_Revision;
        internal int revision => m_Revision;

        private void OnValidate()
        {
            System.Threading.Interlocked.Increment(ref m_Revision);
        }
#endif
    }
}
