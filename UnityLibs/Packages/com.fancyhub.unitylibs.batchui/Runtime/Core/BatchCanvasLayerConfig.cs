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
        internal AtlasLayerSettings(SpriteAtlas atlas) { m_Atlas = atlas; }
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
        [SerializeField] private LayerType m_LayerType;
        [Tooltip("Optional layer material. Graphics without an assigned material inherit it; assigned materials must match.")]
        [SerializeField] private Material m_Material;
        [SerializeField] private AtlasLayerSettings m_AtlasSettings;
        [SerializeField] private FontLayerSettings m_FontSettings;

        // Preserve references serialized by versions with flat resource fields.
        [SerializeField, HideInInspector] private SpriteAtlas m_Atlas;
        [SerializeField, HideInInspector] private Font m_Font;
        [SerializeField, HideInInspector] private int m_Type;

        public string name { get { MigrateLegacySettings(); return m_Name; } }
        public LayerType type { get { MigrateLegacySettings(); return m_LayerType; } }
        public Material material { get { MigrateLegacySettings(); return m_Material; } }
        public AtlasLayerSettings atlasSettings { get { MigrateLegacySettings(); return m_AtlasSettings; } }
        public FontLayerSettings fontSettings { get { MigrateLegacySettings(); return m_FontSettings; } }
        public SpriteAtlas atlas { get { MigrateLegacySettings(); return m_AtlasSettings.atlas; } }
        public BatchTextFont font { get { MigrateLegacySettings(); return m_FontSettings.font; } }

        public LayerDefinition() { }

        internal LayerDefinition(LayerDefinition source)
        {
            source.MigrateLegacySettings();
            m_Name = source.m_Name;
            m_LayerType = source.m_LayerType;
            m_Material = source.m_Material;
            m_AtlasSettings = source.m_AtlasSettings;
            m_FontSettings = source.m_FontSettings;
        }

        internal void MigrateLegacySettings()
        {
            // Unity object references are resolved before this main-thread migration.
            if (m_Atlas != null) m_AtlasSettings = new AtlasLayerSettings(m_Atlas);
            if ((int)m_LayerType == 0)
            {
                if (m_Type == (int)LayerType.Atlas || m_Type == (int)LayerType.Font)
                    m_LayerType = (LayerType)m_Type;
                else
                    m_LayerType = m_Font != null && m_Atlas == null ? LayerType.Font : LayerType.Atlas;
            }
            m_Atlas = null;
            m_Font = null;
            m_Type = 0;
        }
    }

    [CreateAssetMenu(fileName = "BatchCanvasLayerConfig", menuName = "fancyhub/Batch UI/Canvas Layer Config")]
    public sealed class BatchCanvasLayerConfig : ScriptableObject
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
