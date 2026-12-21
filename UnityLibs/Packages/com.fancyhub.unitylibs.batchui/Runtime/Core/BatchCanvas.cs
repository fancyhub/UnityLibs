/*************************************************************************************
 * Author  : cunyu.fan
 * Time    : 2026/12/17
 * Title   :
 * Desc    :
*************************************************************************************/

using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FH.BatchUI
{
    /// <summary>Connects Unity canvas updates and graphic changes to the batch data manager.</summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RectTransform))]
    [AddComponentMenu("fancyhub/Batch UI/Batch Canvas")]
    public sealed partial class BatchCanvas : UIBehaviour, ICanvasElement
    {
        [SerializeField, Tooltip("Shared layer configuration. Layer order determines draw order.")]
        private BatchCanvasLayerConfig m_LayerConfig;

        private BatchCanvasDataMgr _LayerMgr;
        private Canvas m_Canvas;
        [NonSerialized] private bool m_EventsRegistered;
        private bool m_Updating;
        private bool m_RenderOrderDirty = true;
        private bool m_UpdatingRenderOrder;
        private int m_FontTextureRevision;
        private Canvas.WillRenderCanvases m_PreRenderHandler;
        private Action<Font> m_FontRebuiltHandler;
        private Action<BatchTextFont> m_FontChangedHandler;

        public BatchCanvasLayerConfig layerConfig => m_LayerConfig;
        internal int fontTextureRevision => m_FontTextureRevision;

        partial void TrackEditorLayers();
        partial void UntrackEditorLayers();
        partial void PrepareEditorUpdate();
        partial void CheckEditorGraphic(BatchGraphic graphic, ref bool skip, ref bool resourcesChanged);

        private BatchCanvasDataMgr LayerMgr
        {
            get
            {
                if (_LayerMgr == null)
                {
                    _LayerMgr = new BatchCanvasDataMgr((RectTransform)transform);
                    if (!isActiveAndEnabled) _LayerMgr.SetVisible(false);
                    TrackEditorLayers();
                }
                return _LayerMgr;
            }
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            RegisterEvents();
            m_Canvas = FindCanvas(transform);
            LayerMgr.SetVisible(true);
            LayerMgr.MarkAllDirty();
        }

        protected override void OnDisable()
        {
            if (!CanvasUpdateRegistry.IsRebuildingGraphics() && !CanvasUpdateRegistry.IsRebuildingLayout())
                CanvasUpdateRegistry.UnRegisterCanvasElementForRebuild(this);
            _LayerMgr?.SetVisible(false);
            base.OnDisable();
        }

        protected override void OnDestroy()
        {
            UnregisterEvents();
            UntrackEditorLayers();
            if (_LayerMgr != null)
            {
                _LayerMgr.DetachGraphics(this);
                _LayerMgr.Destroy();
                _LayerMgr = null;
            }
            base.OnDestroy();
        }

        private void OnPreWillRenderCanvases()
        {
            if (_LayerMgr == null || m_Updating) return;
            m_Updating = true;
            try
            {
                if (!isActiveAndEnabled)
                {
                    _LayerMgr.FlushLayout();
                    return;
                }

                PrepareEditorUpdate();
                var state = new BatchGraphic.CanvasState(m_Canvas);
                _LayerMgr.CheckGraphicDirty(in state, this);
                if (!isActiveAndEnabled || _LayerMgr == null) return;
                _LayerMgr.Prepare(m_LayerConfig);
                if (!isActiveAndEnabled || _LayerMgr == null) return;
                EnsureRenderOrder();

                // Prepare every canvas before the registry rebuilds the meshes.
                if (m_Canvas != null && !CanvasUpdateRegistry.IsRebuildingGraphics())
                    CanvasUpdateRegistry.RegisterCanvasElementForGraphicRebuild(this);
            }
            finally { m_Updating = false; }
        }

        public void Rebuild(CanvasUpdate phase)
        {
            if (phase != CanvasUpdate.LatePreRender || !isActiveAndEnabled ||
                m_Canvas == null || _LayerMgr == null || m_Updating) return;
            m_Updating = true;
            try
            {
                // Layout may have changed transforms after preparation.
                var state = new BatchGraphic.CanvasState(m_Canvas);
                _LayerMgr.CheckGraphicDirty(in state, this);
                if (isActiveAndEnabled && _LayerMgr != null) _LayerMgr.Build();
            }
            finally { m_Updating = false; }
        }

        public void LayoutComplete() { }
        public void GraphicUpdateComplete() { }

        protected override void OnTransformParentChanged()
        {
            base.OnTransformParentChanged();
            RefreshCanvas();
        }

        protected override void OnCanvasHierarchyChanged()
        {
            base.OnCanvasHierarchyChanged();
            RefreshCanvas();
        }

        private void RefreshCanvas()
        {
            if (!isActiveAndEnabled) return;
            m_Canvas = FindCanvas(transform);
            _LayerMgr?.MarkAllDirty();
        }

        protected override void OnRectTransformDimensionsChange()
        {
            base.OnRectTransformDimensionsChange();
            if (isActiveAndEnabled && _LayerMgr != null)
                _LayerMgr.OnCanvasRectChanged(((RectTransform)transform).pivot);
        }

        private void OnTransformChildrenChanged()
        {
            if (!m_UpdatingRenderOrder) m_RenderOrderDirty = true;
        }

        private void EnsureRenderOrder()
        {
            if (!m_RenderOrderDirty || _LayerMgr == null) return;
            m_RenderOrderDirty = false;
            m_UpdatingRenderOrder = true;
            try { _LayerMgr.SetAsLastSibling(); }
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

        private void RegisterEvents()
        {
            if (m_EventsRegistered) return;
            if (m_PreRenderHandler == null) m_PreRenderHandler = OnPreWillRenderCanvases;
            if (m_FontRebuiltHandler == null) m_FontRebuiltHandler = OnFontTextureRebuilt;
            if (m_FontChangedHandler == null) m_FontChangedHandler = OnFontChanged;
            Canvas.preWillRenderCanvases += m_PreRenderHandler;
            Font.textureRebuilt += m_FontRebuiltHandler;
            BatchTextFont.fontChanged += m_FontChangedHandler;
            m_EventsRegistered = true;
        }

        private void UnregisterEvents()
        {
            if (!m_EventsRegistered) return;
            Canvas.preWillRenderCanvases -= m_PreRenderHandler;
            Font.textureRebuilt -= m_FontRebuiltHandler;
            BatchTextFont.fontChanged -= m_FontChangedHandler;
            m_EventsRegistered = false;
        }

        internal void Register(BatchGraphic graphic)
        {
            // Graphics may still be active while this component is disabled.
            RegisterEvents();
            LayerMgr.OnRegister(graphic);
        }

        internal void Unregister(BatchGraphic graphic) => _LayerMgr?.OnUnregister(graphic);
        internal void NotifyHierarchyChanged(BatchGraphic graphic) => _LayerMgr?.OnHierarchyChanged(graphic);
        internal void NotifyResourcesChanged(BatchGraphic graphic) => _LayerMgr?.OnResourcesChanged(graphic);

        internal void CheckGraphicForEditor(BatchGraphic graphic, ref bool skip, ref bool resourcesChanged)
        {
            CheckEditorGraphic(graphic, ref skip, ref resourcesChanged);
        }

        /// <summary>Rebuilds the draw order after reordering containers at runtime.</summary>
        public void SetOrderDirty() => _LayerMgr?.MarkAllOrderDirty();

        private void OnFontTextureRebuilt(Font font)
        {
            unchecked { ++m_FontTextureRevision; }
            _LayerMgr?.OnFontRebuilt(font);
        }

        private void OnFontChanged(BatchTextFont font) => _LayerMgr?.OnFontChanged(font);
    }
}
