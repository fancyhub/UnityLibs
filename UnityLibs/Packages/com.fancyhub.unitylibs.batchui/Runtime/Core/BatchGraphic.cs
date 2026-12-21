/*************************************************************************************
 * Author  : cunyu.fan
 * Time    : 2026/12/17
 * Title   : 
 * Desc    : 
*************************************************************************************/

using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FH.BatchUI
{
    /// <summary>Resources used by BatchCanvas to select a layer.</summary>
    public readonly struct GraphicLayerDefine
    {
        public readonly LayerType type;
        public readonly int layerIndex;
        // The material explicitly assigned to the graphic; null inherits the layer's material.
        public readonly Material material;
        public readonly Sprite sprite;
        public readonly BatchTextFont font;

        public GraphicLayerDefine(int layerIndex, Sprite sprite, Material material)
        {
            type = LayerType.Atlas;
            this.layerIndex = layerIndex;
            this.material = material;
            this.sprite = sprite;
            font = null;
        }

        public GraphicLayerDefine(int layerIndex, BatchTextFont font, Material material)
        {
            type = LayerType.Font;
            this.layerIndex = layerIndex;
            this.material = material;
            sprite = null;
            this.font = font;
        }
    }

    /// <summary>Common state and change notifications for a batched UI element.</summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RectTransform))]
    public abstract partial class BatchGraphic : UIBehaviour
    {

        [SerializeField, InspectorName("Color")] protected Color m_Color = Color.white;
        [SerializeField] private Material m_Material;
        [SerializeField, Tooltip("-1 selects the first matching layer; otherwise this is the BatchCanvas layer index.")]
        private int m_LayerIndex = -1;

        private bool m_DataDirty = true;
        private Sprite m_InvalidDrawSprite;
        private string m_SpriteDrawError;

        // Most graphics share their owner's Canvas. Read these native properties once per pass.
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
        }

        private BatchCanvas m_BatchCanvas;
        private Canvas m_Canvas;
        private RectTransform m_RectTransform;
        private bool m_HasWorldMatrix;
        private Matrix4x4 m_LastWorldMatrix;
        private int m_SiblingIndex;
        private Rect m_LastRect;
        private CanvasState m_LastCanvasState;


        public Color color
        {
            get => m_Color;
            set { if (m_Color == value) return; m_Color = value; SetVerticesDirty(); }
        }

        protected virtual Material defaultMaterial => Graphic.defaultGraphicMaterial;
        protected Material assignedMaterial => m_Material;

        public Material material
        {
            get => m_Material != null ? m_Material : defaultMaterial;
            set { if (m_Material == value) return; m_Material = value; SetLayerDirty(); }
        }

        public int layerIndex
        {
            get => m_LayerIndex;
            set { if (m_LayerIndex == value) return; m_LayerIndex = value; SetLayerDirty(); }
        }

        /// <summary>
        /// Writes geometry. Do not change BatchCanvas registration, layer resources,
        /// or hierarchy from this callback.
        /// </summary>
        protected internal abstract void Draw(BatchMeshRenderer renderer);

        /// <summary>
        /// Prepares resources for rendering. Geometry may be dirtied and fonts may be
        /// requested, but registration, layer resources, and hierarchy must not change.
        /// Overrides should call the base implementation to flush pending layout.
        /// </summary>
        protected internal virtual void PrepareForRender() { FlushLayout(); }
        internal virtual void OnBatchCanvasChanged() { }

        /// <summary>Returns layer resources without changing BatchUI state or hierarchy.</summary>
        protected internal virtual bool TryGetLayerResources(out GraphicLayerDefine resources)
        {
            resources = default;
            return false;
        }

        protected bool CanDrawSprite(Sprite sprite)
        {
            string error = null;
            if (sprite != null)
            {
                if (sprite.texture == null) error = "Sprite texture is not available; ensure its atlas is loaded.";
                else if (sprite.associatedAlphaSplitTexture != null) error = "Sprites with a separate alpha texture are not supported.";
                else if (sprite.packed && (sprite.packingMode == SpritePackingMode.Tight || sprite.packingRotation != SpritePackingRotation.None))
                    error = "Only rectangular sprites without atlas rotation are supported.";
            }
            if (error == null)
            {
                m_InvalidDrawSprite = null;
                m_SpriteDrawError = null;
                return true;
            }
            if (m_InvalidDrawSprite != sprite || m_SpriteDrawError != error)
            {
                m_InvalidDrawSprite = sprite;
                m_SpriteDrawError = error;
                Debug.LogError("BatchGraphic: " + error + " The graphic was skipped.", this);
            }
            return false;
        }

        public virtual void SetVerticesDirty()
        {
            m_DataDirty = true;
        }

        internal void ClearDataDirty() { m_DataDirty = false; }

        /// <summary>Notifies the owner that resources may require another layer and the graphic needs rebuilding.</summary>
        public virtual void SetLayerDirty()
        {
            m_DataDirty = true;
            if (isActiveAndEnabled && m_BatchCanvas != null)
                m_BatchCanvas.NotifyResourcesChanged(this);
        }

        /// <summary>Compatibility alias for resource changes that may affect the layer.</summary>
        public virtual void SetMaterialDirty() { SetLayerDirty(); }

        /// <summary>Requests a layout update without changing BatchUI registration or layer resources.</summary>
        public virtual void FlushLayout() { }

        public BatchCanvas batchCanvas => m_BatchCanvas;
        public Canvas canvas => m_Canvas;
        public RectTransform rectTransform
        {
            get
            {
                if (m_RectTransform == null) m_RectTransform = GetComponent<RectTransform>();
                return m_RectTransform;
            }
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            m_DataDirty = true;
            m_HasWorldMatrix = false;
            RebindBatchCanvas();
        }

        protected override void OnDisable()
        {
            if (m_BatchCanvas != null) m_BatchCanvas.Unregister(this);
            m_BatchCanvas = null;
            m_Canvas = null;
            base.OnDisable();
        }

        protected override void OnTransformParentChanged()
        {
            base.OnTransformParentChanged();
            BatchCanvas previous = m_BatchCanvas;
            RebindBatchCanvas();
            // A new parent can put this graphic at the same sibling index.
            if (m_BatchCanvas != null && previous == m_BatchCanvas)
            {
                m_SiblingIndex = rectTransform.GetSiblingIndex();
                m_BatchCanvas.NotifyHierarchyChanged(this);
            }
            SetVerticesDirty();
        }

        protected override void OnCanvasHierarchyChanged()
        {
            base.OnCanvasHierarchyChanged();
            if (!isActiveAndEnabled) return;
            RebindBatchCanvas();
            SetLayerDirty();
        }

        protected override void OnRectTransformDimensionsChange()
        {
            base.OnRectTransformDimensionsChange();
            SetVerticesDirty();
        }

        protected override void OnDidApplyAnimationProperties()
        {
            base.OnDidApplyAnimationProperties();
            SetLayerDirty();
        }

        public void RebindBatchCanvas()
        {
            BatchCanvas next = isActiveAndEnabled ? GetComponentInParent<BatchCanvas>() : null;
            m_Canvas = BatchCanvas.FindCanvas(transform);
            if (m_BatchCanvas == next) return;

            if (m_BatchCanvas != null) m_BatchCanvas.Unregister(this);
            m_BatchCanvas = next;
            OnBatchCanvasChanged();
            if (m_BatchCanvas == null) return;
            m_SiblingIndex = rectTransform.GetSiblingIndex();
            m_BatchCanvas.Register(this);
        }

        internal void DetachBatchCanvas(BatchCanvas owner)
        {
            if (m_BatchCanvas != owner) return;
            m_BatchCanvas = null;
        }

        internal bool CheckDataDirty(in CanvasState ownerState)
        {
            RectTransform rectTransform = this.rectTransform;
            int sibling = rectTransform.GetSiblingIndex();
            if (m_SiblingIndex != sibling)
            {
                m_SiblingIndex = sibling;
                m_BatchCanvas.NotifyHierarchyChanged(this);
            }
            Matrix4x4 matrix = rectTransform.localToWorldMatrix;
            Rect rect = rectTransform.rect;
            CanvasState state = ReferenceEquals(m_Canvas, ownerState.canvas) ? ownerState : new CanvasState(m_Canvas);
            if (!m_HasWorldMatrix || !m_LastWorldMatrix.Equals(matrix) || m_LastRect != rect ||
                m_LastCanvasState.scale != state.scale || m_LastCanvasState.pixelPerfect != state.pixelPerfect ||
                m_LastCanvasState.referencePixelsPerUnit != state.referencePixelsPerUnit)
            {
                m_LastWorldMatrix = matrix;
                m_LastRect = rect;
                m_LastCanvasState = state;
                m_HasWorldMatrix = true;
                m_DataDirty = true;
            }
            return m_DataDirty;
        }
    }
}
