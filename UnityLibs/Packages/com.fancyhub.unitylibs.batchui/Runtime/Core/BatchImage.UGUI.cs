/*************************************************************************************
 * Author  : cunyu.fan
 * Time    : 2026/12/17
 * Title   : 
 * Desc    : 
*************************************************************************************/

using UnityEngine;
using UnityEngine.UI;

namespace FH.BatchUI
{
    public partial class BatchImage : ILayoutElement
    {
        private bool m_LayoutDirty;

        public float pixelsPerUnit
        {
            get
            {
                float reference = canvas != null ? canvas.referencePixelsPerUnit : 100f;
                return m_Sprite != null && reference > 0f ? m_Sprite.pixelsPerUnit / reference : 1f;
            }
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            SetLayoutDirty();
        }

        protected override void OnDisable()
        {
            if (rectTransform != null) LayoutRebuilder.MarkLayoutForRebuild(rectTransform);
            base.OnDisable();
        }

        public override void FlushLayout()
        {
            if (!m_LayoutDirty || !isActiveAndEnabled) return;
            m_LayoutDirty = false;
            LayoutRebuilder.MarkLayoutForRebuild(rectTransform);
        }

        private void SetLayoutDirty()
        {
            m_LayoutDirty = true;
            if (batchCanvas == null && isActiveAndEnabled && !CanvasUpdateRegistry.IsRebuildingLayout())
                FlushLayout();
        }

        internal override void OnBatchCanvasChanged()
        {
            if (m_LayoutDirty && batchCanvas == null && isActiveAndEnabled &&
                !CanvasUpdateRegistry.IsRebuildingLayout())
                FlushLayout();
        }

        public void SetNativeSize()
        {
            if (m_Sprite == null || pixelsPerUnit <= 0f) return;
            rectTransform.anchorMax = rectTransform.anchorMin;
            rectTransform.sizeDelta = m_Sprite.rect.size / pixelsPerUnit;
            SetVerticesDirty();
        }

        public void CalculateLayoutInputHorizontal() { }
        public void CalculateLayoutInputVertical() { }
        public float minWidth => 0f;
        public float preferredWidth => m_Sprite != null ? m_Sprite.rect.width / pixelsPerUnit : 0f;
        public float flexibleWidth => -1f;
        public float minHeight => 0f;
        public float preferredHeight => m_Sprite != null ? m_Sprite.rect.height / pixelsPerUnit : 0f;
        public float flexibleHeight => -1f;
        public int layoutPriority => 0;
    }
}
