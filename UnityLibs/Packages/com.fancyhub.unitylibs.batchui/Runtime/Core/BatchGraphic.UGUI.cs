/*************************************************************************************
 * Author  : cunyu.fan
 * Time    : 2026/12/17
 * Title   : 
 * Desc    : 
*************************************************************************************/

using UnityEngine;

namespace FH.BatchUI
{
    public abstract partial class BatchGraphic
    {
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
                m_BatchCanvas.NotifyChanged(this, BatchGraphicChange.Hierarchy);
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
                m_BatchCanvas.NotifyChanged(this, BatchGraphicChange.Hierarchy);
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
