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
    public sealed partial class BatchCanvas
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
            [SerializeField, Tooltip("Optional layer material. Graphics without an assigned material inherit it; assigned materials must match.")]
            private Material m_Material;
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

        [SerializeField, Tooltip("Shared layer configuration. Layer order determines draw order.")]
        private BatchCanvasLayerConfig m_LayerConfig;

        // Retain layers from existing canvases until they are migrated to an asset.
        [SerializeField, HideInInspector] private List<LayerDefinition> m_Layers = new List<LayerDefinition>();

        public BatchCanvasLayerConfig layerConfig => m_LayerConfig;

        // A value copy keeps the active layer state independent of serialized
        // LayerDefinition objects exposed for inspection.
        internal readonly struct LayerSettings
        {
            public readonly LayerType type;
            public readonly Material material;
            public readonly SpriteAtlas atlas;
            public readonly BatchTextFont font;

            public LayerSettings(LayerDefinition source)
            {
                type = source != null ? source.type : default;
                material = source != null ? source.material : null;
                atlas = type == LayerType.Atlas ? source.atlas : null;
                font = type == LayerType.Font ? source.font : null;
            }
        }

        private IReadOnlyList<LayerDefinition> m_RuntimeLayerView;

        /// <summary>Live configuration in edit mode, a fixed snapshot during play.</summary>
        public IReadOnlyList<LayerDefinition> layers
        {
            get
            {
#if UNITY_EDITOR
                if (!Application.isPlaying) return GetEditorLayerView();
                RefreshPlaySession();
#endif
                if (m_RuntimeLayerView == null) m_RuntimeLayerView = CreateLayerSnapshot();
                return m_RuntimeLayerView;
            }
        }

        private IReadOnlyList<LayerDefinition> CreateLayerSnapshot()
        {
            IReadOnlyList<LayerDefinition> definitions = GetSourceLayers();
            int count = definitions != null ? definitions.Count : 0;
            LayerDefinition[] view = new LayerDefinition[count];
            for (int i = 0; i < count; ++i)
            {
                LayerDefinition source = definitions[i];
                view[i] = source != null ? new LayerDefinition(source) : null;
            }
            return Array.AsReadOnly(view);
        }

        private IReadOnlyList<LayerDefinition> GetSourceLayers()
        {
            return m_LayerConfig != null ? m_LayerConfig.layers : m_Layers;
        }

#if !UNITY_EDITOR
        protected override void Awake()
        {
            base.Awake();
            if (m_RuntimeLayerView == null) m_RuntimeLayerView = CreateLayerSnapshot();
        }
#endif
    }
}
