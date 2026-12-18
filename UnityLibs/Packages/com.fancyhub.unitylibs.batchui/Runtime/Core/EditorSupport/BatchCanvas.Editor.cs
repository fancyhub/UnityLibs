/*************************************************************************************
 * Author  : cunyu.fan
 * Time    : 2026/12/17
 * Title   : 
 * Desc    : 
*************************************************************************************/

#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;

namespace FH.BatchUI
{
    public sealed partial class BatchCanvas
    {
        private bool m_ConfigurationDirty;
        private HierarchyObserver m_HierarchyObserver;
        private List<LayerDefinition> m_ViewSource;
        private IReadOnlyList<LayerDefinition> m_EditorLayerView;
        private int m_SnapshotSession = -1;
        private BatchCanvasLayerConfig m_ObservedConfig;
        private int m_ObservedConfigRevision;

        private IReadOnlyList<LayerDefinition> GetEditorLayerView()
        {
            if (m_LayerConfig != null) return m_LayerConfig.layers;
            if (m_Layers == null) m_Layers = new List<LayerDefinition>();
            if (m_EditorLayerView == null || !ReferenceEquals(m_ViewSource, m_Layers))
            {
                m_ViewSource = m_Layers;
                m_EditorLayerView = m_Layers.AsReadOnly();
            }
            return m_EditorLayerView;
        }

        private void RefreshPlaySession()
        {
            if (m_SnapshotSession == BatchCanvasEditor.playSession) return;
            m_SnapshotSession = BatchCanvasEditor.playSession;
            m_RuntimeLayerView = null;
        }

        partial void TrackEditorLayers() => BatchCanvasEditor.Track(m_Core.layers);

        partial void UntrackEditorLayers() => BatchCanvasEditor.Untrack(m_Core.layers);

        protected override void OnValidate()
        {
            base.OnValidate();
            // Defer destruction and creation to the next main-thread canvas update.
            m_ConfigurationDirty = true;
        }

        partial void PrepareEditorUpdate()
        {
            if (Application.isPlaying)
            {
                m_HierarchyObserver = null;
                m_ConfigurationDirty = false;
                return;
            }

            int revision = m_LayerConfig != null ? m_LayerConfig.revision : 0;
            if (m_ObservedConfig != m_LayerConfig || m_ObservedConfigRevision != revision)
            {
                m_ObservedConfig = m_LayerConfig;
                m_ObservedConfigRevision = revision;
                m_ConfigurationDirty = true;
            }

            if (m_ConfigurationDirty && m_Core.layers.isCreated)
            {
                m_Core.ResetLayers();
                if (m_Core.graphics.Count > 0) MarkDirty();
            }
            m_ConfigurationDirty = false;
            if (m_Core.graphics.Count == 0)
            {
                m_HierarchyObserver = null;
                return;
            }
            if (m_HierarchyObserver == null) m_HierarchyObserver = new HierarchyObserver(this);
            m_HierarchyObserver.BeginCheck();
        }

        partial void CheckEditorGraphic(BatchGraphic graphic, ref bool skip)
        {
            if (graphic.ConsumeValidatePending()) m_CheckScratch.Add(graphic);
            skip = m_HierarchyObserver != null && !m_HierarchyObserver.Observe(graphic);
        }
    }
}
#endif
