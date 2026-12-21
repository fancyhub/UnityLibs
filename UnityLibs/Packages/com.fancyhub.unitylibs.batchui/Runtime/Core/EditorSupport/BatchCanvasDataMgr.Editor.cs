#if UNITY_EDITOR
using UnityEngine;

namespace FH.BatchUI
{
    internal sealed partial class BatchCanvasDataMgr
    {
        private int _LastConfigRevision;

        partial void CheckEditorConfiguration(BatchCanvasLayerConfig config, ref bool shouldCreate)
        {
            if (!Application.isPlaying && config != null && _LastConfigRevision != config.revision)
                shouldCreate = true;
            if (shouldCreate) _LastConfigRevision = config != null ? config.revision : 0;
        }

        internal void CheckEditorGraphics(HierarchyObserver observer)
        {
            m_GraphicScratch.Clear();
            foreach (GraphicData entry in m_GraphicDict.Values)
                if (entry.graphic != null) m_GraphicScratch.Add(entry.graphic);
            try
            {
                foreach (BatchGraphic graphic in m_GraphicScratch)
                {
                    if (_Destroyed || graphic == null || !IsRegistered(graphic)) continue;
                    bool resourcesChanged = graphic.ConsumeValidatePending();
                    observer?.Observe(graphic);
                    if (resourcesChanged && IsRegistered(graphic)) OnResourcesChanged(graphic);
                }
            }
            finally { m_GraphicScratch.Clear(); }
        }
    }
}
#endif
