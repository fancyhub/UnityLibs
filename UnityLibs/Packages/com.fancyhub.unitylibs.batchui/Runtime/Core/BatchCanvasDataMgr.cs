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
    /// <summary>Owns the runtime layers and coordinates their rendering resources.</summary>
    internal sealed class BatchCanvasDataMgr
    {
        private RectTransform _BatchCavnasRectTran;
        private RectTransform _CanvasRendersRoot;
        private readonly List<BatchRendererLayer> m_Layers = new List<BatchRendererLayer>();
        private BatchCanvasLayerConfig _LastConfig;
        private bool _RebuildAll = false;
#if UNITY_EDITOR
        private int _LastConfigRevision = 0;
#endif
        private bool _Destroyed = false;
        private bool _LayersInitialized;
        private int _UpdateDepth;
        private bool _DestroyImmediate;

        internal sealed class GraphicData
        {
            public int layer;
            public string error;
            public BatchGraphic graphic;
        }

        private readonly Dictionary<int, GraphicData> m_GraphicDict = new();


        internal int count => m_Layers.Count;
        internal int graphicCount => m_GraphicDict.Count;
        internal BatchRendererLayer this[int index] => m_Layers[index];

        internal BatchCanvasDataMgr(RectTransform batchCanvasRecty)
        {
            _BatchCavnasRectTran = batchCanvasRecty;
            if (_CanvasRendersRoot == null)
                _CanvasRendersRoot = _CreateStretchChildRect("Batch Canvas Renderers", _BatchCavnasRectTran);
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
        internal void FlushLayout()
        {
            m_GraphicScratch.Clear();
            foreach (var p in m_GraphicDict)
            {
                if (p.Value.graphic != null)
                    m_GraphicScratch.Add(p.Value.graphic);
            }
            try
            {
                foreach (BatchGraphic graphic in m_GraphicScratch)
                    if (!_Destroyed && graphic != null && IsRegistered(graphic)) graphic.FlushLayout();
            }
            finally { m_GraphicScratch.Clear(); }
        }

        internal void CheckGraphicDirty(in BatchGraphic.CanvasState state, BatchCanvas owner)
        {
            m_GraphicScratch.Clear();
            foreach (var p in m_GraphicDict)
            {
                if (p.Value.graphic != null)
                    m_GraphicScratch.Add(p.Value.graphic);
            }
            try
            {
                foreach (BatchGraphic graphic in m_GraphicScratch)
                {
                    if (_Destroyed || owner == null || graphic == null || !IsRegistered(graphic)) continue;
                    graphic.FlushLayout();
                    if (_Destroyed || owner == null || !IsRegistered(graphic)) continue;
                    bool skip = false;
                    bool resourcesChanged = false;
                    owner.CheckGraphicForEditor(graphic, ref skip, ref resourcesChanged);
                    if (!IsRegistered(graphic)) continue;
                    if (resourcesChanged) OnResourcesChanged(graphic);
                    if (!skip && graphic.CheckDataDirty(in state)) OnGraphicDirty(graphic);
                }
            }
            finally
            {
                m_GraphicScratch.Clear();
            }
        }

        internal void DetachGraphics(BatchCanvas owner)
        {
            foreach (GraphicData entry in m_GraphicDict.Values)
                if (entry.graphic != null) entry.graphic.DetachBatchCanvas(owner);
        }

        internal void OnGraphicDirty(BatchGraphic graphic)
        {
            if (_Destroyed || graphic == null || !m_GraphicDict.TryGetValue(graphic.GetInstanceID(), out var entry)) return;
            _GetLayer(entry.layer)?.MarkDirty();
        }

        internal void OnResourcesChanged(BatchGraphic graphic)
        {
            if (_Destroyed || graphic == null || !m_GraphicDict.TryGetValue(graphic.GetInstanceID(), out var entry)) return;
            if (_RebuildAll) return;
            int next = _FindLayerIndex(graphic);
            if (entry.layer != next)
            {
                _GetLayer(entry.layer)?.MarkOrderDirty();
                entry.layer = next;
                _GetLayer(next)?.MarkOrderDirty();
            }
            else _GetLayer(next)?.MarkDirty();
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
            if (_Destroyed) return;
            foreach (BatchRendererLayer layer in m_Layers)
                if (layer.definition.type == LayerType.Font && layer.definition.font == font) layer.MarkDirty();
        }

        internal void OnCanvasRectChanged(Vector2 pivot)
        {
            if (_Destroyed)
                return;
            if (_CanvasRendersRoot != null)
            {
                _CanvasRendersRoot.pivot = pivot;
                _CanvasRendersRoot.offsetMin = Vector2.zero;
                _CanvasRendersRoot.offsetMax = Vector2.zero;
            }
            foreach (BatchRendererLayer layer in m_Layers)
            {
                layer.UpdateRect(pivot);
                layer.MarkDirty();
            }
        }

        internal void MarkDirty(int index)
        {
            _GetLayer(index)?.MarkDirty();
        }

        internal void MarkOrderDirty(int index)
        {
            _GetLayer(index)?.MarkOrderDirty();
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
            if (_CanvasRendersRoot != null)
            {
                _CanvasRendersRoot.gameObject.SetActive(visible);
            }
        }

        internal void SetAsLastSibling()
        {
            if (_CanvasRendersRoot != null) _CanvasRendersRoot.SetAsLastSibling();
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
            if (_CanvasRendersRoot != null)
            {
                _CanvasRendersRoot.gameObject.SetActive(false);
                if (_DestroyImmediate || !Application.isPlaying) Object.DestroyImmediate(_CanvasRendersRoot.gameObject);
                else Object.Destroy(_CanvasRendersRoot.gameObject);
                _CanvasRendersRoot = null;
            }
        }

        internal void Prepare(BatchCanvasLayerConfig config)
        {
            if (_Destroyed) return;
            ++_UpdateDepth;
            try
            {
                _BuildStep_CreateRendererLayers(config);
                if (_Destroyed) return;
                _BuildStep_RemvoeInvalidGraphics();
                _BuildStep_RefindAllLayerIndex();
                _BuildStep_ReorderRendererLayerGraphics();
                _BuildStep_PrepareForRenderer();
            }
            finally { _EndUpdate(); }
        }

        internal void Build()
        {
            if (_Destroyed) return;
            ++_UpdateDepth;
            try
            {
                // Layout or a callback may have changed the hierarchy since Prepare.
                _BuildStep_RemvoeInvalidGraphics();
                _BuildStep_RefindAllLayerIndex();
                _BuildStep_ReorderRendererLayerGraphics();
                _BuildStep_GenMesh();
                if (!_Destroyed) _BuildStep_SubmitMesh();
            }
            finally { _EndUpdate(); }
        }

        private void _EndUpdate()
        {
            if (--_UpdateDepth == 0 && _Destroyed) _DestroyResources();
        }

        private void _BuildStep_CreateRendererLayers(BatchCanvasLayerConfig config)
        {
            //1. check param
            {
                bool shouldCreate = !_LayersInitialized || _LastConfig != config;
#if UNITY_EDITOR
                if (!Application.isPlaying && config != null && _LastConfigRevision != config.revision)
                    shouldCreate = true;
#endif
                if (!shouldCreate)
                    return;

                _LayersInitialized = true;
                _LastConfig = config;
#if UNITY_EDITOR
                if (config != null)
                    _LastConfigRevision = config.revision;
#endif
            }

            //2. destroy old
            {
                foreach (var p in m_Layers)
                    p.Destroy();
                m_Layers.Clear();
            }

            //3. create new 
            if (_LastConfig != null)
            {
                var definitions = config.layers;
                for (int i = 0; i < definitions.Count; ++i)
                {
                    var sub = _CreateStretchChildRect("BatchCanvasRender " + i, _CanvasRendersRoot);
                    var canvasRenderer = sub.gameObject.AddComponent<CanvasRenderer>();
                    m_Layers.Add(new BatchRendererLayer(new RenderLayerDefinition(definitions[i]), canvasRenderer));
                }
            }

            _RebuildAll = true;
        }


        private static List<int> s_TempForRemove = new List<int>();
        private void _BuildStep_RemvoeInvalidGraphics()
        {
            s_TempForRemove.Clear();
            foreach (var p in m_GraphicDict)
            {
                if (p.Value.graphic == null)
                {
                    _GetLayer(p.Value.layer)?.MarkOrderDirty();
                    s_TempForRemove.Add(p.Key);
                }
            }

            foreach (var p in s_TempForRemove)
                m_GraphicDict.Remove(p);
        }

        private void _BuildStep_RefindAllLayerIndex()
        {
            if (!_RebuildAll)
                return;
            _RebuildAll = false;

            foreach (var p in m_GraphicDict)
            {
                p.Value.layer = _FindLayerIndex(p.Value.graphic);
            }

            foreach (var p in m_Layers)
                p.MarkOrderDirty();
        }

        private void _BuildStep_ReorderRendererLayerGraphics()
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
                var all = _CollectAll(_BatchCavnasRectTran);
                try
                {
                    foreach (BatchRendererLayer layer in m_Layers)
                        layer.BeginReorder();

                    foreach (var p in all)
                    {
                        if (p == null || !m_GraphicDict.TryGetValue(p.GetInstanceID(), out var entry))
                            continue;

                        if (entry.layer >= 0 && entry.layer < m_Layers.Count)
                            m_Layers[entry.layer].AddReorderedGraphic(p);
                    }

                    foreach (BatchRendererLayer layer in m_Layers)
                        layer.FinishReorder();
                }
                finally { _CollectScratch.Clear(); }
            }
        }

        private void _BuildStep_PrepareForRenderer()
        {
            foreach (var p in m_Layers)
            {
                if (_Destroyed) break;
                p.PrepareForRender(); // 可能会触发font的变化
            }
        }

        private void _BuildStep_GenMesh()
        {
            foreach (BatchRendererLayer layer in m_Layers)
            {
                if (_Destroyed) break;
                layer.BuildMesh();
            }
        }

        private void _BuildStep_SubmitMesh()
        {
            foreach (BatchRendererLayer layer in m_Layers)
                layer.SubmitMesh();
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
            if (!graphic.TryGetLayerResources(out var graphicLayerDefinition))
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

        private static RectTransform _CreateStretchChildRect(string name, RectTransform parent)
        {
            var gameObject = new GameObject(name, typeof(RectTransform));
            gameObject.hideFlags = HideFlags.HideInHierarchy | HideFlags.DontSave;
            RectTransform rect = (RectTransform)gameObject.transform;
            rect.SetParent(parent.transform, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = parent.pivot;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            rect.localRotation = Quaternion.identity;
            rect.localScale = Vector3.one;

            return rect;
        }
    }
}
