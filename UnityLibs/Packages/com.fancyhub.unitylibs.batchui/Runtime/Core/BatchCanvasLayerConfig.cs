/*************************************************************************************
 * Author  : cunyu.fan
 * Time    : 2026/12/17
 * Title   : 
 * Desc    : 
*************************************************************************************/

using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.U2D;

namespace FH.BatchUI
{
    public enum LayerType
    {
        Atlas = 1,
        Font = 2
    }

    [Serializable]
    public struct AtlasLayerSettings
    {
        [SerializeField] private SpriteAtlas m_Atlas;
        public SpriteAtlas atlas => m_Atlas;
    }

    [Serializable]
    public struct FontLayerSettings
    {
        [SerializeField] private BatchTextFont m_Font;
        public BatchTextFont font => m_Font;
    }


    [Serializable]
    public sealed class LayerDefinition
    {
        [SerializeField] private string m_Name = "Layer";
        [SerializeField] private LayerType m_LayerType = LayerType.Atlas;
        [Tooltip("Optional layer material. Graphics without an assigned material inherit it; assigned materials must match.")]
        [SerializeField] private Material m_Material;
        [SerializeField] private AtlasLayerSettings m_AtlasSettings;
        [SerializeField] private FontLayerSettings m_FontSettings;

        public string name => m_Name;
        public LayerType type => m_LayerType;
        public Material material => m_Material;
        public AtlasLayerSettings atlasSettings => m_AtlasSettings;
        public FontLayerSettings fontSettings => m_FontSettings;
        public SpriteAtlas atlas => m_AtlasSettings.atlas;
        public BatchTextFont font => m_FontSettings.font;

        public LayerDefinition() { }
    }

    [CreateAssetMenu(fileName = "BatchCanvasLayerConfig", menuName = "fancyhub/Batch UI/Canvas Layer Config")]
    public sealed partial class BatchCanvasLayerConfig : ScriptableObject
    {
        [SerializeField] private List<LayerDefinition> m_Layers = new List<LayerDefinition> { new LayerDefinition() };

        private List<LayerDefinition> m_ViewSource;
        private IReadOnlyList<LayerDefinition> m_LayerView;

        public IReadOnlyList<LayerDefinition> layers
        {
            get
            {
                if (m_Layers == null) m_Layers = new List<LayerDefinition>();
                if (m_LayerView == null || !ReferenceEquals(m_ViewSource, m_Layers))
                {
                    m_ViewSource = m_Layers;
                    m_LayerView = m_Layers.AsReadOnly();
                }
                return m_LayerView;
            }
        }

    }
}
