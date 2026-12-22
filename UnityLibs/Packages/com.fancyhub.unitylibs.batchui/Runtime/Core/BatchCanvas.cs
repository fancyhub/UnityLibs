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
        internal enum GraphicCallbackPhase { None, Prepare, Draw, Match }

        internal readonly struct GraphicCallbackState
        {
            internal readonly GraphicCallbackPhase phase;
            internal readonly BatchGraphic graphic;
            internal GraphicCallbackState(GraphicCallbackPhase phase, BatchGraphic graphic)
            {
                this.phase = phase;
                this.graphic = graphic;
            }
        }

        [SerializeField, Tooltip("Shared layer configuration. Layer order determines draw order.")]
        private BatchCanvasLayerConfig m_LayerConfig;

        private BatchCanvasDataMgr _LayerMgr;
        private Canvas m_Canvas;
        [NonSerialized] private bool m_EventsRegistered;
        private bool m_Updating;
        private GraphicCallbackState m_GraphicCallback;
        private int m_FontTextureRevision;
        private Canvas.WillRenderCanvases m_PreRenderHandler;
        private Action<Font> m_FontRebuiltHandler;
        private Action<BatchTextFont> m_FontChangedHandler;

        public BatchCanvasLayerConfig layerConfig => m_LayerConfig;
        internal int fontTextureRevision => m_FontTextureRevision;
        internal Canvas unityCanvas => m_Canvas;

        partial void TrackEditorLayers();
        partial void UntrackEditorLayers();
        partial void PrepareEditorUpdate();

        private BatchCanvasDataMgr LayerMgr
        {
            get
            {
                if (_LayerMgr == null)
                {
                    _LayerMgr = new BatchCanvasDataMgr(this, (RectTransform)transform);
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
            ReportRestrictedChange("disable the BatchCanvas", this);
            if (!CanvasUpdateRegistry.IsRebuildingGraphics() && !CanvasUpdateRegistry.IsRebuildingLayout())
                CanvasUpdateRegistry.UnRegisterCanvasElementForRebuild(this);
            _LayerMgr?.SetVisible(false);
            base.OnDisable();
        }

        protected override void OnDestroy()
        {
            ReportRestrictedChange("destroy the BatchCanvas", this);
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
                if (!isActiveAndEnabled) return;

                PrepareEditorUpdate();
                if (!isActiveAndEnabled || _LayerMgr == null) return;
                _LayerMgr.PrepareForRender(m_LayerConfig);
                if (!isActiveAndEnabled || _LayerMgr == null) return;
                // Prepare every canvas before the registry rebuilds the meshes.
                if (m_Canvas != null && !CanvasUpdateRegistry.IsRebuildingGraphics())
                    CanvasUpdateRegistry.RegisterCanvasElementForGraphicRebuild(this);
            }
            finally { m_Updating = false; }
        }

        void ICanvasElement.Rebuild(CanvasUpdate phase)
        {
            if (phase != CanvasUpdate.LatePreRender || !isActiveAndEnabled ||
                m_Canvas == null || _LayerMgr == null || m_Updating) return;
            m_Updating = true;
            try
            {
                _LayerMgr.Build();
            }
            finally { m_Updating = false; }
        }
        Transform ICanvasElement.transform => base.transform;
        void ICanvasElement.LayoutComplete() { }
        void ICanvasElement.GraphicUpdateComplete() { }
        bool ICanvasElement.IsDestroyed() { return base.IsDestroyed(); }

        protected override void OnTransformParentChanged()
        {
            ReportRestrictedChange("change the BatchCanvas hierarchy", this);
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
            ReportRestrictedChange("change the BatchCanvas hierarchy", this);
            _LayerMgr?.MarkAllOrderDirty();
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
            ReportRestrictedChange("register a graphic", graphic);
            if (m_GraphicCallback.phase != GraphicCallbackPhase.None) _LayerMgr?.RequestRematch();
            // Graphics may still be active while this component is disabled.
            RegisterEvents();
            LayerMgr.OnRegister(graphic);
        }

        internal void Unregister(BatchGraphic graphic)
        {
            ReportRestrictedChange("unregister a graphic", graphic);
            if (m_GraphicCallback.phase != GraphicCallbackPhase.None) _LayerMgr?.RequestRematch();
            _LayerMgr?.OnUnregister(graphic);
        }

        internal void NotifyHierarchyChanged(BatchGraphic graphic)
        {
            ReportRestrictedChange("change graphic hierarchy or order", graphic);
            _LayerMgr?.OnHierarchyChanged(graphic);
        }

        internal void NotifyResourcesChanged(BatchGraphic graphic)
        {
            ReportRestrictedChange("change graphic layer resources", graphic);
            if (m_GraphicCallback.phase != GraphicCallbackPhase.None)
            {
                // Avoid recursively matching resources changed from a matching callback.
                _LayerMgr?.RequestRematch();
                return;
            }
            _LayerMgr?.OnResourcesChanged(graphic);
        }

        /// <summary>Rebuilds the draw order after reordering containers at runtime.</summary>
        public void SetOrderDirty()
        {
            ReportRestrictedChange("change graphic order", this);
            _LayerMgr?.MarkAllOrderDirty();
        }

        // Graphic callbacks may dirty geometry or request fonts/layout, but must not
        // change registration, layer resources, or hierarchy on this BatchCanvas.
        internal GraphicCallbackState BeginGraphicCallback(GraphicCallbackPhase phase, BatchGraphic graphic)
        {
            var previous = m_GraphicCallback;
            m_GraphicCallback = new GraphicCallbackState(phase, graphic);
            return previous;
        }

        internal void EndGraphicCallback(GraphicCallbackState previous) => m_GraphicCallback = previous;

        private void ReportRestrictedChange(string change, UnityEngine.Object context)
        {
            if (m_GraphicCallback.phase == GraphicCallbackPhase.None) return;
            Debug.LogError($"BatchCanvas: cannot {change} during a graphic {m_GraphicCallback.phase} callback " +
                $"({(m_GraphicCallback.graphic != null ? m_GraphicCallback.graphic.name : "destroyed graphic")}). " +
                "Make this change outside BatchUI callbacks.", context != null ? context : this);
        }

        private void OnFontTextureRebuilt(Font font)
        {
            unchecked { ++m_FontTextureRevision; }
            _LayerMgr?.OnFontRebuilt(font);
        }

        private void OnFontChanged(BatchTextFont font) => _LayerMgr?.OnFontChanged(font);
    }

    // Owns the hidden UGUI objects used to submit the manager's layer meshes.
    internal sealed class BatchCanvasRenderHost
    {
        private RectTransform m_Root;

        internal BatchCanvasRenderHost(RectTransform owner)
        {
            m_Root = CreateStretchChild("__BatchCanvasRenderers", owner);
            m_Root.SetAsFirstSibling();
        }

        internal BatchRendererLayer CreateLayer(BatchCanvas owner, RenderLayerDefinition definition, int index)
        {
            RectTransform child = CreateStretchChild("BatchCanvasRender " + index, m_Root);
            return new BatchRendererLayer(owner, definition, child.gameObject.AddComponent<CanvasRenderer>());
        }

        internal void SetVisible(bool visible)
        {
            if (m_Root != null) m_Root.gameObject.SetActive(visible);
        }

        internal void UpdateRect(Vector2 pivot)
        {
            if (m_Root == null) return;
            SetStretchPivot(m_Root, pivot);
            for (int i = 0; i < m_Root.childCount; ++i)
            {
                if (m_Root.GetChild(i) is RectTransform child) SetStretchPivot(child, pivot);
            }
        }

        internal void Destroy(bool immediate)
        {
            if (m_Root == null) return;
            GameObject root = m_Root.gameObject;
            m_Root = null;
            root.SetActive(false);
            if (immediate || !Application.isPlaying) UnityEngine.Object.DestroyImmediate(root);
            else UnityEngine.Object.Destroy(root);
        }

        private static RectTransform CreateStretchChild(string name, RectTransform parent)
        {
            var gameObject = new GameObject(name, typeof(RectTransform));
            gameObject.hideFlags = HideFlags.DontSave | HideFlags.HideInHierarchy;
            //gameObject.hideFlags = HideFlags.DontSave ;
            var rect = (RectTransform)gameObject.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            SetStretchPivot(rect, parent.pivot);
            rect.localRotation = Quaternion.identity;
            rect.localScale = Vector3.one;
            return rect;
        }

        private static void SetStretchPivot(RectTransform rect, Vector2 pivot)
        {
            rect.pivot = pivot;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
    }
}
