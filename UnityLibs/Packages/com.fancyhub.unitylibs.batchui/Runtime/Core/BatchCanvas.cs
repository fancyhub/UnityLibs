/*************************************************************************************
 * Author  : cunyu.fan
 * Time    : 2026/12/17
 * Title   : 
 * Desc    : 
*************************************************************************************/

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_PROFILER
using Unity.Profiling;
#endif

namespace FH.BatchUI
{
    /// <summary>Bridges Unity canvas updates and graphic notifications to BatchCanvasCore.</summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RectTransform))]
    [AddComponentMenu("FancyHub/Batch UI/Batch Canvas")]
    public sealed partial class BatchCanvas : UIBehaviour, ICanvasElement
    {
#if ENABLE_PROFILER
        private static readonly ProfilerMarker RebuildMarker = new ProfilerMarker("BatchUI.Rebuild");
        private static readonly ProfilerMarker CheckGraphicsMarker = new ProfilerMarker("BatchUI.CheckGraphics");
        private static readonly ProfilerMarker HierarchyMarker = new ProfilerMarker("BatchUI.CollectHierarchy");
#endif

        private readonly BatchCanvasCore m_Core = new BatchCanvasCore();
        private readonly List<BatchGraphic> m_CheckScratch = new List<BatchGraphic>();
        private bool m_CheckingDirtyGraphics;
        private Canvas m_Canvas;
        private bool m_Dirty;
        private bool m_DeferredRegistration;
        private bool m_RenderOrderDirty;
        private bool m_UpdatingRenderOrder;
        private bool m_EnablePending;

        // Implementations live in EditorSupport and disappear in Player builds.
        partial void TrackEditorLayers();
        partial void UntrackEditorLayers();
        partial void PrepareEditorUpdate();
        partial void CheckEditorGraphic(BatchGraphic graphic, ref bool skip);

        protected override void OnEnable()
        {
            base.OnEnable();
            TrackEditorLayers();
            m_Core.active = true;
            m_Canvas = FindCanvas(transform);
            Canvas.preWillRenderCanvases -= OnPreWillRenderCanvases;
            Canvas.preWillRenderCanvases += OnPreWillRenderCanvases;
            m_EnablePending = true;
        }

        protected override void OnDisable()
        {
            Canvas.preWillRenderCanvases -= OnPreWillRenderCanvases;
            m_Core.active = false;
            if (CanvasUpdateRegistry.IsRebuildingGraphics())
            {
                // Keep the last meshes if a graphic disables the canvas while drawing.
                m_Core.Invalidate();
                m_Dirty = true;
            }
            else if (!CanvasUpdateRegistry.IsRebuildingLayout())
                CanvasUpdateRegistry.UnRegisterCanvasElementForRebuild(this);
            m_Core.layers.SetVisible(false);
            base.OnDisable();
        }

        protected override void OnDestroy()
        {
            UntrackEditorLayers();
            foreach (BatchGraphic graphic in m_Core.graphics)
                if (graphic != null) graphic.DetachBatchCanvas(this);
            m_Core.Clear();
            base.OnDestroy();
        }

        private void OnPreWillRenderCanvases()
        {
            if (!isActiveAndEnabled) return;
            PrepareEditorUpdate();
            if (!m_Core.layers.isCreated)
            {
                m_Core.layers.Create(this, layers);
                m_RenderOrderDirty = true;
            }
            EnsureRenderOrder();
            CheckDirtyGraphics();
            if (!isActiveAndEnabled) return;
            if (m_EnablePending)
            {
                m_Core.layers.SetVisible(true);
                m_EnablePending = false;
                m_DeferredRegistration = m_Dirty;
            }
            // A rebuild requested during the previous graphic update cannot be
            // registered until the registry has finished processing its queue.
            if (m_DeferredRegistration && m_Dirty) RequestRebuild();
        }

        protected override void OnTransformParentChanged()
        {
            base.OnTransformParentChanged();
            MarkCanvasHierarchyChanged();
        }

        protected override void OnCanvasHierarchyChanged()
        {
            base.OnCanvasHierarchyChanged();
            MarkCanvasHierarchyChanged();
        }

        private void MarkCanvasHierarchyChanged()
        {
            if (!isActiveAndEnabled) return;
            m_Canvas = FindCanvas(transform);
            if (m_Core.graphics.Count > 0)
            {
                m_Core.Invalidate();
                m_Dirty = true;
            }
            if (m_Dirty) RequestRebuild();
        }

        protected override void OnRectTransformDimensionsChange()
        {
            base.OnRectTransformDimensionsChange();
            if (!isActiveAndEnabled || m_Core.layers.count == 0) return;
            Vector2 pivot = ((RectTransform)transform).pivot;
            m_Core.layers.UpdateRect(pivot);
            MarkDirty();
        }

        private void OnTransformChildrenChanged()
        {
            if (!m_UpdatingRenderOrder) m_RenderOrderDirty = true;
        }

        private void EnsureRenderOrder()
        {
            if (!m_RenderOrderDirty || !isActiveAndEnabled) return;
            m_RenderOrderDirty = false;
            m_UpdatingRenderOrder = true;
            try
            {
                m_Core.layers.SetAsLastSibling();
            }
            finally { m_UpdatingRenderOrder = false; }
        }

        internal static Canvas FindCanvas(Transform start)
        {
            for (Transform current = start; current != null; current = current.parent)
            {
                Canvas parentCanvas = current.GetComponent<Canvas>();
                if (parentCanvas != null && parentCanvas.isActiveAndEnabled) return parentCanvas;
            }
            return null;
        }

        internal void Register(BatchGraphic graphic)
        {
            if (m_Core.Register(graphic)) MarkDirty();
        }

        internal void Unregister(BatchGraphic graphic)
        {
            if (m_Core.Unregister(graphic)) MarkDirty();
        }

        internal void NotifyChanged(BatchGraphic graphic, BatchGraphicChange changes)
        {
            if (m_Core.NotifyChanged(graphic, changes)) MarkDirty();
        }

        /// <summary>
        /// Rebuilds draw order in all layers on the next canvas update.
        /// Call once after reordering containers at runtime.
        /// </summary>
        public void SetOrderDirty()
        {
            m_Core.SetOrderDirty();
            MarkDirty();
        }

        private void MarkDirty()
        {
            if (m_Dirty) return;
            m_Dirty = true;
            if (m_CheckingDirtyGraphics || m_EnablePending) m_DeferredRegistration = true;
            else RequestRebuild();
        }

        private void RequestRebuild()
        {
            if (!isActiveAndEnabled || m_Canvas == null) return;
            if (CanvasUpdateRegistry.IsRebuildingGraphics())
            {
                m_DeferredRegistration = true;
                return;
            }
            m_DeferredRegistration = false;
            CanvasUpdateRegistry.RegisterCanvasElementForGraphicRebuild(this);
        }

        public void Rebuild(CanvasUpdate phase)
        {
            if (phase != CanvasUpdate.LatePreRender || !m_Dirty || !isActiveAndEnabled ||
                m_Canvas == null) return;
            if (s_RebuildInProgress)
            {
                // The shared hierarchy list belongs to another rebuild.
                m_DeferredRegistration = true;
                return;
            }
            s_RebuildInProgress = true;
            try { RebuildLayers(); }
            finally
            {
                _Temp.Clear();
                s_RebuildInProgress = false;
            }
        }

        private void RebuildLayers()
        {
#if ENABLE_PROFILER
            using var rebuildSample = RebuildMarker.Auto();
#endif
            m_Dirty = false;
            m_DeferredRegistration = false;
            m_Core.Prepare();
            if (m_Core.active && m_Core.needsOrder)
            {
#if ENABLE_PROFILER
                using var hierarchySample = HierarchyMarker.Auto();
#endif
                m_Core.Reorder(CollectHierarchyOrder(this));
            }
            if (m_Core.BuildAndSubmit())
            {
                m_Dirty = true;
                m_DeferredRegistration = true;
            }
        }

        private void CheckDirtyGraphics()
        {
#if ENABLE_PROFILER
            using var checkSample = CheckGraphicsMarker.Auto();
#endif
            if (m_CheckingDirtyGraphics || m_Core.graphics.Count == 0) return;
            m_CheckingDirtyGraphics = true;
            try
            {
                var state = new BatchGraphic.CanvasState(m_Canvas);
                foreach (BatchGraphic graphic in m_Core.graphics)
                {
                    if (graphic == null)
                    {
                        m_CheckScratch.Add(graphic);
                        continue;
                    }
                    bool skip = false;
                    CheckEditorGraphic(graphic, ref skip);
                    if (!skip && graphic.CheckDataDirty(in state) && m_Core.MarkGraphicDirty(graphic))
                        MarkDirty();
                }

                // Defer callbacks that may mutate registration until enumeration ends.
                foreach (BatchGraphic graphic in m_CheckScratch)
                {
                    if (graphic == null) Unregister(graphic);
                    else if (m_Core.IsRegistered(graphic)) graphic.SetLayerDirty();
                }
            }
            finally
            {
                m_CheckScratch.Clear();
                m_CheckingDirtyGraphics = false;
            }
        }

        public void LayoutComplete() { }
        public void GraphicUpdateComplete() { }

        private static readonly List<BatchGraphic> _Temp = new List<BatchGraphic>();
        private static bool s_RebuildInProgress;
        private static List<BatchGraphic> CollectHierarchyOrder(Component self)
        {
            _Temp.Clear();
            self.GetComponentsInChildren(false, _Temp);
            return _Temp;
        }
    }
}
