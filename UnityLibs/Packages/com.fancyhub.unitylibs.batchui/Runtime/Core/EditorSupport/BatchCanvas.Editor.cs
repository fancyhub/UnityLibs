/*************************************************************************************
 * Author  : cunyu.fan
 * Time    : 2026/12/17
 * Title   : 
 * Desc    : 
*************************************************************************************/

#if UNITY_EDITOR
using UnityEngine;

namespace FH.BatchUI
{
    public sealed partial class BatchCanvas
    {
        private bool m_ConfigurationDirty;
        private HierarchyObserver m_HierarchyObserver;

        partial void TrackEditorLayers()
        {
            if (_LayerMgr != null) BatchCanvasEditor.Track(_LayerMgr);
        }

        partial void UntrackEditorLayers()
        {
            if (_LayerMgr != null) BatchCanvasEditor.Untrack(_LayerMgr);
        }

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

            if (m_ConfigurationDirty) LayerMgr.MarkAllDirty();
            m_ConfigurationDirty = false;
            if (LayerMgr.graphicCount == 0)
            {
                m_HierarchyObserver = null;
                return;
            }
            if (m_HierarchyObserver == null) m_HierarchyObserver = new HierarchyObserver(this);
            m_HierarchyObserver.BeginCheck();
        }

        partial void CheckEditorGraphic(BatchGraphic graphic, ref bool skip, ref bool resourcesChanged)
        {
            resourcesChanged = graphic.ConsumeValidatePending();
            skip = m_HierarchyObserver != null && !m_HierarchyObserver.Observe(graphic);
        }
    }
}
#endif
