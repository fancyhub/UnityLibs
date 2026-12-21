/*************************************************************************************
 * Author  : cunyu.fan
 * Time    : 2026/12/17
 * Title   : 
 * Desc    : 
*************************************************************************************/

using System;
using UnityEngine;
using UnityEngine.Sprites;

namespace FH.BatchUI
{
    public class ImageTextGlyph
    {
        private Sprite m_Sprite;
        private bool m_CacheValid;
        private float m_Aspect;
        private Vector4 m_NormalizedEdges;
        private Vector4 m_OuterUV;

        public Sprite Sprite
        {
            get => m_Sprite;
            set { if (m_Sprite == value) return; m_Sprite = value; Invalidate(); }
        }

        internal void Invalidate() { m_CacheValid = false; }

        private void EnsureCache()
        {
            if (m_CacheValid || m_Sprite == null) return;
            Rect rect = m_Sprite.rect;
            m_Aspect = rect.height > 0f ? rect.width / rect.height : 1f;
            float width = Mathf.Max(1f, Mathf.Round(rect.width));
            float height = Mathf.Max(1f, Mathf.Round(rect.height));
            Vector4 padding = DataUtility.GetPadding(m_Sprite);
            m_NormalizedEdges = new Vector4(padding.x / width, padding.y / height,
                (width - padding.z) / width, (height - padding.w) / height);
            m_OuterUV = DataUtility.GetOuterUV(m_Sprite);
            m_CacheValid = true;
        }

        internal float GetWidth(float height)
        {
            EnsureCache();
            return m_CacheValid ? height * m_Aspect : height;
        }

        internal Quad CreateQuad(Rect rect, Color32 color)
        {
            EnsureCache();
            float left = rect.x + rect.width * m_NormalizedEdges.x;
            float bottom = rect.y + rect.height * m_NormalizedEdges.y;
            float right = rect.x + rect.width * m_NormalizedEdges.z;
            float top = rect.y + rect.height * m_NormalizedEdges.w;
            return new Quad(new Rect(left, bottom, right - left, top - bottom), m_OuterUV, color);
        }
    }

}
