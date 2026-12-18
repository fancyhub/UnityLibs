/*************************************************************************************
 * Author  : cunyu.fan
 * Time    : 2026/12/17
 * Title   : 
 * Desc    : 
*************************************************************************************/

using System.Collections.Generic;
using UnityEngine;
#if ENABLE_PROFILER
using Unity.Profiling;
#endif

namespace FH.BatchUI
{
    [System.Flags]
    internal enum BatchGraphicChange { PossibleLayerChange = 1, Hierarchy = 2 }

    /// <summary>Owns graphic membership, layer invalidation and the prepare/build/submit sequence.</summary>
    internal sealed class BatchCanvasCore
    {
#if ENABLE_PROFILER
        private static readonly ProfilerMarker PrepareMarker = new ProfilerMarker("BatchUI.PrepareGraphics");
        private static readonly ProfilerMarker AssignMarker = new ProfilerMarker("BatchUI.AssignLayers");
        private static readonly ProfilerMarker BuildMarker = new ProfilerMarker("BatchUI.BuildLayers");
        private static readonly ProfilerMarker SubmitMarker = new ProfilerMarker("BatchUI.SubmitLayers");
#endif
        internal sealed class GraphicData
        {
            public int layer = -1;
            public string error;
        }

        private readonly Dictionary<BatchGraphic, GraphicData> m_Lookup = new Dictionary<BatchGraphic, GraphicData>();
        private readonly List<BatchGraphic> m_GraphicScratch = new List<BatchGraphic>();
        private bool m_HierarchyDirty = true;
        private bool m_AssignmentDirty = true;
        private bool m_BuildingLayers;
        private bool m_PreparingDirtyLayers;

        internal readonly BatchLayerManager layers = new BatchLayerManager();
        internal Dictionary<BatchGraphic, GraphicData>.KeyCollection graphics => m_Lookup.Keys;
        internal bool active { get; set; }
        internal bool needsOrder => m_HierarchyDirty;
        internal bool shouldAbortLayerBuild => !active || m_AssignmentDirty || m_HierarchyDirty;

        internal bool IsRegistered(BatchGraphic graphic) => m_Lookup.ContainsKey(graphic);

        internal bool Register(BatchGraphic graphic)
        {
            if (graphic == null || m_Lookup.ContainsKey(graphic)) return false;
            var entry = new GraphicData();
            m_Lookup.Add(graphic, entry);
            if (layers.isCreated) AssignGraphic(graphic, entry);
            if (entry.layer < 0) m_AssignmentDirty = true;
            m_HierarchyDirty = true;
            return true;
        }

        internal bool Unregister(BatchGraphic graphic)
        {
            if (ReferenceEquals(graphic, null) || !m_Lookup.TryGetValue(graphic, out GraphicData entry)) return false;
            MarkHierarchyDirty(entry);
            m_Lookup.Remove(graphic);
            return true;
        }

        internal bool MarkGraphicDirty(BatchGraphic graphic)
        {
            if (!m_Lookup.TryGetValue(graphic, out GraphicData entry) || entry.layer < 0) return false;
            layers.MarkDirty(entry.layer);
            return true;
        }

        internal bool NotifyChanged(BatchGraphic graphic, BatchGraphicChange changes)
        {
            if (graphic == null || !m_Lookup.TryGetValue(graphic, out GraphicData entry)) return false;
            if ((changes & BatchGraphicChange.Hierarchy) != 0) MarkHierarchyDirty(entry);
            if ((changes & BatchGraphicChange.PossibleLayerChange) != 0)
            {
                if (layers.isCreated) AssignGraphic(graphic, entry);
                layers.MarkDirty(entry.layer);
                // Abort an in-flight build before any stale layer can be submitted.
                if (m_BuildingLayers || m_PreparingDirtyLayers || entry.layer < 0) m_AssignmentDirty = true;
            }
            return true;
        }

        private void MarkHierarchyDirty(GraphicData entry)
        {
            m_HierarchyDirty = true;
            layers.MarkOrderDirty(entry.layer);
        }

        internal void SetOrderDirty()
        {
            layers.MarkAllOrderDirty();
            m_HierarchyDirty = true;
        }

        internal void Invalidate()
        {
            m_AssignmentDirty = true;
            layers.MarkAllDirty();
        }

        internal void ResetLayers()
        {
            layers.Destroy();
            foreach (GraphicData entry in m_Lookup.Values) entry.layer = -1;
            m_AssignmentDirty = true;
            m_HierarchyDirty = true;
        }

        internal void Clear()
        {
            m_Lookup.Clear();
            layers.Destroy();
        }

        // Prepare may invalidate a dynamic font and change assignments. Resolve
        // these changes before the adapter collects the active hierarchy once.
        internal void Prepare()
        {
            if (!m_AssignmentDirty) PrepareGraphics(false);
            if (!m_AssignmentDirty || !active) return;
            PrepareGraphics(true);
            if (!active) return;

#if ENABLE_PROFILER
            using var assignSample = AssignMarker.Auto();
#endif
            m_AssignmentDirty = false;
            m_HierarchyDirty = true;
            m_GraphicScratch.AddRange(m_Lookup.Keys);
            try
            {
                foreach (BatchGraphic graphic in m_GraphicScratch)
                {
                    if (!active) return;
                    if (graphic != null && m_Lookup.TryGetValue(graphic, out GraphicData entry))
                        AssignGraphic(graphic, entry, true);
                }
            }
            finally { m_GraphicScratch.Clear(); }
        }

        private void PrepareGraphics(bool prepareAll)
        {
#if ENABLE_PROFILER
            using var prepareSample = PrepareMarker.Auto();
#endif
            m_PreparingDirtyLayers = !prepareAll;
            try
            {
                if (prepareAll || m_HierarchyDirty)
                {
                    // Ordered lists still describe the previous frame. Use the
                    // current assignments for newly registered or moved graphics.
                    foreach (var pair in m_Lookup)
                    {
                        int layer = pair.Value.layer;
                        if (prepareAll || (layer >= 0 && layers[layer].dirty))
                            m_GraphicScratch.Add(pair.Key);
                    }
                }
                else
                {
                    for (int i = 0; i < layers.count; ++i)
                    {
                        BatchLayer layer = layers[i];
                        if (layer.dirty) m_GraphicScratch.AddRange(layer.graphics);
                    }
                }

                foreach (BatchGraphic graphic in m_GraphicScratch)
                {
                    if (!active) return;
                    if (graphic != null && (!m_HierarchyDirty || m_Lookup.ContainsKey(graphic)))
                        graphic.PrepareForRender();
                }
            }
            finally
            {
                m_GraphicScratch.Clear();
                m_PreparingDirtyLayers = false;
            }
        }

        internal void Reorder(List<BatchGraphic> hierarchy)
        {
            m_HierarchyDirty = false;
            layers.BeginReorder();
            for (int i = 0; i < hierarchy.Count; ++i)
            {
                BatchGraphic graphic = hierarchy[i];
                if (graphic == null || !m_Lookup.TryGetValue(graphic, out GraphicData entry)) continue;
                layers.AddReorderedGraphic(entry.layer, graphic);
            }
            layers.FinishReorder();
        }

        private void AssignGraphic(BatchGraphic graphic, GraphicData entry, bool rebuilding = false)
        {
            bool hasResources = graphic.TryGetLayerResources(out BatchGraphic.LayerResources resources);
            int targetLayer = hasResources ? layers.FindLayer(in resources) : -1;
            if (targetLayer >= 0) entry.error = null;
            else if (rebuilding)
            {
                Report(graphic, entry, hasResources
                    ? "No layer matches the selected index, material, SpriteAtlas or font."
                    : "The graphic does not provide atlas or font layer resources.");
            }

            if (entry.layer == targetLayer) return;
            layers.MarkOrderDirty(entry.layer);
            layers.MarkOrderDirty(targetLayer);
            entry.layer = targetLayer;
            m_HierarchyDirty = true;
        }

        /// <summary>Returns true when a later pass is needed to finish the build.</summary>
        internal bool BuildAndSubmit()
        {
            if (!active) return true;
            bool retry = shouldAbortLayerBuild;
            if (retry) layers.MarkAllDirty();
            else
            {
                m_BuildingLayers = true;
                try
                {
#if ENABLE_PROFILER
                    using var buildSample = BuildMarker.Auto();
#endif
                    retry = layers.Build(this);
                }
                finally { m_BuildingLayers = false; }
            }

            // A change in a later layer may have invalidated an earlier one.
            if (!active) return true;
#if ENABLE_PROFILER
            using var submitSample = SubmitMarker.Auto();
#endif
            layers.Submit();
            return retry;
        }

        private static void Report(BatchGraphic graphic, GraphicData entry, string message)
        {
            if (entry.error == message) return;
            entry.error = message;
            Debug.LogError("BatchCanvas: " + message + " The graphic was skipped.", graphic);
        }
    }
}
