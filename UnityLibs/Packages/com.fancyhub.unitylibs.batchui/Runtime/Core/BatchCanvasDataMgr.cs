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
    /// <summary>Owns the runtime layers and coordinates their rendering resources.</summary>
    internal sealed partial class BatchCanvasDataMgr
    {
#if ENABLE_PROFILER
        private static readonly ProfilerMarker UpdateLayersMarker = new ProfilerMarker("BatchUI.UpdateLayers");
        private static readonly ProfilerMarker PrepareMarker = new ProfilerMarker("BatchUI.Prepare");
        private static readonly ProfilerMarker CreateLayersMarker = new ProfilerMarker("BatchUI.CreateLayers");
        private static readonly ProfilerMarker CollectGraphicsMarker = new ProfilerMarker("BatchUI.CollectGraphics");
        private static readonly ProfilerMarker RematchLayersMarker = new ProfilerMarker("BatchUI.RematchLayers");
        private static readonly ProfilerMarker ResourceChangeMarker = new ProfilerMarker("BatchUI.ResourceChange");
        private static readonly ProfilerMarker PrepareGraphicsMarker = new ProfilerMarker("BatchUI.PrepareGraphics");
        private static readonly ProfilerMarker ReorderLayersMarker = new ProfilerMarker("BatchUI.ReorderLayers");
        private static readonly ProfilerMarker BuildMarker = new ProfilerMarker("BatchUI.Build");
#endif
        private RectTransform _BatchCavnasRectTran;
        private readonly BatchCanvas _Owner;
        private readonly BatchCanvasRenderHost _RenderHost;
        private readonly List<BatchRendererLayer> m_Layers = new List<BatchRendererLayer>();
        private BatchCanvasLayerConfig _LastConfig;
        private bool _RebuildAll = false;
        private bool _Destroyed = false;
        private bool _LayersInitialized;
        private int _UpdateDepth;
        private bool _DestroyImmediate;
        private bool _HasCanvasState;
        private CanvasState _LastCanvasState;

        partial void CheckEditorConfiguration(BatchCanvasLayerConfig config, ref bool shouldCreate);

        // Most graphics share the BatchCanvas's Unity Canvas.
        internal readonly struct CanvasState
        {
            internal readonly Canvas canvas;
            internal readonly float scale;
            internal readonly bool pixelPerfect;
            internal readonly float referencePixelsPerUnit;

            internal CanvasState(Canvas canvas)
            {
                this.canvas = canvas;
                scale = canvas != null ? canvas.scaleFactor : 0f;
                pixelPerfect = canvas != null && canvas.pixelPerfect;
                referencePixelsPerUnit = canvas != null ? canvas.referencePixelsPerUnit : 0f;
            }

            internal bool Matches(in CanvasState other)
            {
                return ReferenceEquals(canvas, other.canvas) && scale == other.scale &&
                    pixelPerfect == other.pixelPerfect && referencePixelsPerUnit == other.referencePixelsPerUnit;
            }
        }

        internal sealed class GraphicData
        {
            public int layer;
            public BatchGraphic graphic;
        }

        private readonly Dictionary<int, GraphicData> m_GraphicDict = new();


        internal int graphicCount => m_GraphicDict.Count;

        internal BatchCanvasDataMgr(BatchCanvas owner, RectTransform batchCanvasRecty)
        {
            _Owner = owner;
            _BatchCavnasRectTran = batchCanvasRecty;
            _RenderHost = new BatchCanvasRenderHost(_BatchCavnasRectTran);
        }

        internal void OnRegister(BatchGraphic graphic)
        {
            if (_Destroyed)
                return;
            if (graphic == null)
                return;
            int instId = graphic.GetInstanceID();
            if (m_GraphicDict.TryGetValue(instId, out GraphicData entry))
                return;

            int layerIndex = -1;

            if (!_RebuildAll)
                layerIndex = _FindLayerIndex(graphic);

            entry = new GraphicData()
            {
                layer = layerIndex,
                graphic = graphic,
            };
            m_GraphicDict.Add(instId, entry);

            if (layerIndex >= 0)
                m_Layers[layerIndex].MarkOrderDirty();
        }

        internal void OnUnregister(BatchGraphic graphic)
        {
            if (_Destroyed)
                return;
            if (graphic == null)
                return;

            int instId = graphic.GetInstanceID();
            if (!m_GraphicDict.TryGetValue(instId, out GraphicData entry))
                return;

            if (!_RebuildAll && entry.layer >= 0)
                m_Layers[entry.layer].MarkOrderDirty();

            m_GraphicDict.Remove(instId);
        }

        internal void OnHierarchyChanged(BatchGraphic graphic)
        {
            if (_Destroyed)
                return;
            if (graphic == null)
                return;

            int instId = graphic.GetInstanceID();
            if (!m_GraphicDict.TryGetValue(instId, out GraphicData entry))
                return;

            if (!_RebuildAll && entry.layer >= 0)
                m_Layers[entry.layer].MarkOrderDirty();
        }

        internal bool IsRegistered(BatchGraphic graphic)
        {
            return graphic != null && m_GraphicDict.ContainsKey(graphic.GetInstanceID());
        }

        private readonly List<BatchGraphic> m_GraphicScratch = new List<BatchGraphic>();
        internal void DetachGraphics(BatchCanvas owner)
        {
            foreach (GraphicData entry in m_GraphicDict.Values)
                if (entry.graphic != null) entry.graphic.DetachBatchCanvas(owner);
        }

        internal void OnResourcesChanged(BatchGraphic graphic)
        {
            if (_Destroyed || graphic == null || !m_GraphicDict.TryGetValue(graphic.GetInstanceID(), out var entry)) return;
            if (_RebuildAll) return;
#if ENABLE_PROFILER
            using var sample = ResourceChangeMarker.Auto();
#endif
            int next = _FindLayerIndex(graphic);
            if (entry.layer != next)
            {
                _GetLayer(entry.layer)?.MarkOrderDirty();
                entry.layer = next;
                _GetLayer(next)?.MarkOrderDirty();
            }
            else _GetLayer(next)?.MarkDirty();
        }

        internal void RequestRematch()
        {
            if (_Destroyed) return;
            _RebuildAll = true;
            MarkAllOrderDirty();
        }

        internal void OnFontRebuilt(Font font)
        {
            if (_Destroyed)
                return;
            foreach (BatchRendererLayer layer in m_Layers)
            {
                layer.NotifyFontRebuilt(font);
            }
        }

        internal void OnFontChanged(BatchTextFont font)
        {
            if (_Destroyed)
                return;
            foreach (BatchRendererLayer layer in m_Layers)
            {
                if (layer.definition.type == LayerType.Font && layer.definition.font == font)
                    layer.MarkDirty();
            }
        }

        internal void OnCanvasRectChanged(Vector2 pivot)
        {
            if (_Destroyed)
                return;
            _RenderHost.UpdateRect(pivot);
            foreach (BatchRendererLayer layer in m_Layers)
            {
                layer.MarkDirty();
            }
        }

        internal void MarkAllOrderDirty()
        {
            foreach (BatchRendererLayer layer in m_Layers)
                layer.MarkOrderDirty();
        }

        internal void MarkAllDirty()
        {
            foreach (BatchRendererLayer layer in m_Layers)
                layer.MarkDirty();
        }

        internal void SetVisible(bool visible)
        {
            _RenderHost.SetVisible(visible);
        }


        internal void Destroy(bool immediate = false)
        {
            if (_Destroyed)
                return;
            _Destroyed = true;
            _DestroyImmediate = immediate;
            // A font or user callback can destroy the canvas while a layer is drawing.
            // Keep its buffers alive until that call has unwound.
            if (_UpdateDepth != 0)
            {
                MarkAllDirty();
                return;
            }
            _DestroyResources();
        }

        private void _DestroyResources()
        {
            foreach (BatchRendererLayer layer in m_Layers)
                layer.Destroy(_DestroyImmediate);
            m_Layers.Clear();
            m_GraphicDict.Clear();
            _RenderHost.Destroy(_DestroyImmediate);
        }

        internal void PrepareForRender(BatchCanvasLayerConfig config)
        {
            if (_Destroyed) return;
            ++_UpdateDepth;
            try
            {
                UpdateLayers(config);
                if (_Destroyed || !_Owner.isActiveAndEnabled) return;
                var state = new CanvasState(_Owner.unityCanvas);
                Prepare(in state);
            }
            finally
            {
                m_GraphicScratch.Clear();
                _EndUpdate();
            }
        }

        // Configuration, registrations and externally requested ordering are applied
        // before graphic preparation; preparation itself must not rematch layers.
        private void UpdateLayers(BatchCanvasLayerConfig config)
        {
#if ENABLE_PROFILER
            using var sample = UpdateLayersMarker.Auto();
#endif
            CreateLayersIfNeeded(config);
            if (_Destroyed) return;
            CollectGraphics();
            RematchLayersIfNeeded();
            if (!_Destroyed && !_RebuildAll) ReorderLayersIfNeeded();
        }

        // Only data/transform dirtiness and dynamic font requests are checked here.
        private void Prepare(in CanvasState state)
        {
#if ENABLE_PROFILER
            using var sample = PrepareMarker.Auto();
#endif
            if (!_HasCanvasState || !_LastCanvasState.Matches(in state))
            {
                _LastCanvasState = state;
                _HasCanvasState = true;
                MarkAllDirty();
            }
            PrepareGraphics(in state);
        }

        // Build accepts font rebuild notifications; structural/resource changes
        // from graphic callbacks violate the same contract as Prepare.
        internal void Build()
        {
            if (_Destroyed) return;
#if ENABLE_PROFILER
            using var sample = BuildMarker.Auto();
#endif
            ++_UpdateDepth;
            try
            {
                // Layers whose order changed after Prepare are rebuilt next time.
                foreach (BatchRendererLayer layer in m_Layers)
                {
                    if (_Destroyed) break;
                    layer.BuildMesh();
                }
            }
            finally { _EndUpdate(); }
        }

        private void _EndUpdate()
        {
            if (--_UpdateDepth == 0 && _Destroyed) _DestroyResources();
        }

        private void CreateLayersIfNeeded(BatchCanvasLayerConfig config)
        {
            bool shouldCreate = !_LayersInitialized || _LastConfig != config;
            CheckEditorConfiguration(config, ref shouldCreate);
            if (!shouldCreate) return;
#if ENABLE_PROFILER
            using var sample = CreateLayersMarker.Auto();
#endif

            _LayersInitialized = true;
            _LastConfig = config;
            _RebuildAll = true;
            foreach (var layer in m_Layers) layer.Destroy();
            m_Layers.Clear();

            if (config != null)
            {
                var definitions = config.layers;
                for (int i = 0; i < definitions.Count; ++i)
                    m_Layers.Add(_RenderHost.CreateLayer(_Owner, new RenderLayerDefinition(definitions[i]), i));
            }
        }


        private static List<int> s_TempForRemove = new List<int>();
        private void CollectGraphics()
        {
#if ENABLE_PROFILER
            using var sample = CollectGraphicsMarker.Auto();
#endif
            m_GraphicScratch.Clear();
            s_TempForRemove.Clear();
            foreach (var p in m_GraphicDict)
            {
                if (p.Value.graphic == null)
                {
                    _GetLayer(p.Value.layer)?.MarkOrderDirty();
                    s_TempForRemove.Add(p.Key);
                }
                else m_GraphicScratch.Add(p.Value.graphic);
            }

            foreach (var p in s_TempForRemove)
                m_GraphicDict.Remove(p);
        }

        private void RematchLayersIfNeeded()
        {
            if (!_RebuildAll)
                return;
#if ENABLE_PROFILER
            using var sample = RematchLayersMarker.Auto();
#endif
            _RebuildAll = false;

            try
            {
                foreach (var p in m_GraphicDict)
                    p.Value.layer = _FindLayerIndex(p.Value.graphic);
            }
            catch
            {
                RequestRematch();
                throw;
            }

            foreach (var p in m_Layers)
                p.MarkOrderDirty();
        }

        private void ReorderLayersIfNeeded()
        {
            bool hasOrderDirty = false;
            foreach (var p in m_Layers)
            {
                if (p.orderDirty)
                {
                    hasOrderDirty = true;
                    break;
                }
            }
            if (hasOrderDirty)
            {
#if ENABLE_PROFILER
                using var sample = ReorderLayersMarker.Auto();
#endif
                var all = _CollectAll(_BatchCavnasRectTran);
                try
                {
                    foreach (BatchRendererLayer layer in m_Layers)
                        if (layer.orderDirty) layer.graphics.Clear();

                    foreach (var p in all)
                    {
                        if (p == null || !m_GraphicDict.TryGetValue(p.GetInstanceID(), out var entry))
                            continue;

                        if (entry.layer >= 0 && entry.layer < m_Layers.Count && m_Layers[entry.layer].orderDirty)
                            m_Layers[entry.layer].graphics.Add(p);
                    }

                    foreach (BatchRendererLayer layer in m_Layers)
                        layer.orderDirty = false;
                }
                finally { _CollectScratch.Clear(); }
            }
        }

        private void PrepareGraphics(in CanvasState state)
        {
#if ENABLE_PROFILER
            using var sample = PrepareGraphicsMarker.Auto();
#endif
            foreach (BatchGraphic graphic in m_GraphicScratch)
            {
                if (_Destroyed || graphic == null || !graphic.isActiveAndEnabled ||
                    !m_GraphicDict.TryGetValue(graphic.GetInstanceID(), out var entry)) continue;
                if (entry.layer >= 0 && graphic is BatchText text)
                {
                    var previous = _Owner.BeginGraphicCallback(BatchCanvas.GraphicCallbackPhase.Prepare, graphic);
                    try { text.PrepareFont(); }
                    finally { _Owner.EndGraphicCallback(previous); }
                    if (_Destroyed || graphic == null || !m_GraphicDict.TryGetValue(graphic.GetInstanceID(), out entry)) continue;
                }
                if (graphic.CheckDataDirty(in state)) _GetLayer(entry.layer)?.MarkDirty();
            }

            foreach (BatchRendererLayer layer in m_Layers)
            {
                if (_Destroyed) break;
                layer.RefreshFont();
            }
        }

        private BatchRendererLayer _GetLayer(int layerIndex)
        {
            if (layerIndex < 0 || layerIndex >= m_Layers.Count)
                return null;

            return m_Layers[layerIndex];
        }

        private int _FindLayerIndex(BatchGraphic graphic)
        {
            if (graphic == null)
                return -1;
            GraphicLayerDefine graphicLayerDefinition;
            bool hasResources;
            var previous = _Owner.BeginGraphicCallback(BatchCanvas.GraphicCallbackPhase.Match, graphic);
            try { hasResources = graphic.TryGetLayerResources(out graphicLayerDefinition); }
            finally { _Owner.EndGraphicCallback(previous); }
            if (!hasResources)
                return -1;

            int selected = graphicLayerDefinition.layerIndex;
            if (selected < -1 || selected >= m_Layers.Count)
                return -1;

            if (selected >= 0)
                return m_Layers[selected].IsMatch(in graphicLayerDefinition) ? selected : -1;

            for (int i = 0; i < m_Layers.Count; ++i)
                if (m_Layers[i].IsMatch(in graphicLayerDefinition))
                    return i;
            return -1;
        }


        private readonly List<BatchGraphic> _CollectScratch = new List<BatchGraphic>();
        private List<BatchGraphic> _CollectAll(Transform t)
        {
            _CollectScratch.Clear();
            t.GetComponentsInChildren<BatchGraphic>(false, _CollectScratch);
            return _CollectScratch;
        }

    }
}
