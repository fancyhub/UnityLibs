/*************************************************************************************
 * Author  : cunyu.fan
 * Time    : 2026/12/17
 * Title   : 
 * Desc    : 
*************************************************************************************/

using UnityEngine;
using UnityEngine.U2D;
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
            BatchUIEventDispatcher.Register(this);
            m_LayoutDirty = true;
        }

        protected override void OnDisable()
        {
            BatchUIEventDispatcher.Unregister(this);
            if (rectTransform != null) LayoutRebuilder.MarkLayoutForRebuild(rectTransform);
            base.OnDisable();
        }

        internal void OnAtlasRegistered(SpriteAtlas atlas)
        {
            if (atlas != null && m_Sprite != null && atlas.CanBindTo(m_Sprite))
            {
                SetLayerDirty();
            }
        }

        internal void FlushLayout()
        {
            if (!m_LayoutDirty || !isActiveAndEnabled) return;
            m_LayoutDirty = false;
            LayoutRebuilder.MarkLayoutForRebuild(rectTransform);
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
