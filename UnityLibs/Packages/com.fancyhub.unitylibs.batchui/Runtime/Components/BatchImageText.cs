/*************************************************************************************
 * Author  : cunyu.fan
 * Time    : 2026/12/17
 * Title   : 
 * Desc    : 
*************************************************************************************/

using UnityEngine;

namespace FH.BatchUI
{
    /// <summary>Single-line text made from sprites in one atlas texture page.</summary>
    [AddComponentMenu("FancyHub/Batch UI/Batch Image Text")]
    public sealed partial class BatchImageText : BatchGraphic
    {
        public enum HorizontalAlignment { Left, Center, Right }

        [SerializeField] private BatchImageTextFont m_Font;
        [SerializeField, Tooltip("Single-line text; unmapped characters occupy an empty quad.")]
        private string m_Text = "";
        [SerializeField, Min(0f), Tooltip("Rendered height of each sprite. Use a consistent source Sprite rect height and baseline for all characters.")]
        private float m_CharacterHeight = 32f;
        [SerializeField] private float m_Spacing;
        [SerializeField] private HorizontalAlignment m_Alignment = HorizontalAlignment.Center;

        public BatchImageTextFont config
        {
            get => m_Font;
            set
            {
                if (m_Font == value) return;
                m_Font = value;
                SetLayerDirty();
            }
        }
        public string text { get => m_Text; set { if (m_Text == value) return; m_Text = value; SetVerticesDirty(); } }
        public float characterHeight { get => m_CharacterHeight; set { value = Mathf.Max(0f, value); if (m_CharacterHeight == value) return; m_CharacterHeight = value; SetVerticesDirty(); } }
        public float spacing { get => m_Spacing; set { if (m_Spacing == value) return; m_Spacing = value; SetVerticesDirty(); } }
        public HorizontalAlignment alignment { get => m_Alignment; set { if (m_Alignment == value) return; m_Alignment = value; SetVerticesDirty(); } }

        protected internal override bool TryGetLayerResources(out LayerResources resources)
        {
            resources = new LayerResources(layerIndex, m_Font != null ? m_Font.fallbackSprite : null, assignedMaterial);
            return true;
        }

        protected internal override void Draw(BatchMeshRenderer renderer)
        {
            if (string.IsNullOrEmpty(m_Text)) return;
            if (m_Font == null) return;
            if (!CanDrawSprite(m_Font.fallbackSprite)) return;

            float height = Mathf.Max(0f, m_CharacterHeight);
            ImageTextGlyph referenceGlyph = m_Font.fallbackGlyph;
            float totalWidth = 0f;
            if (m_Alignment != HorizontalAlignment.Left)
            {
                int count = 0;
                foreach (Rune rune in Rune.GetItor(m_Text))
                {
                    ImageTextGlyph glyph = m_Font.GetGlyph(rune);
                    if (count++ > 0) totalWidth += m_Spacing;
                    totalWidth += GetCharacterWidth(glyph, referenceGlyph, height);
                }
            }

            Rect rect = rectTransform.rect;
            float x = m_Alignment == HorizontalAlignment.Left ? rect.xMin :
                m_Alignment == HorizontalAlignment.Right ? rect.xMax - totalWidth : rect.center.x - totalWidth * 0.5f;
            float y = rect.center.y - height * 0.5f;
            Color32 tint = color;
            renderer.PushMatrix(transform.localToWorldMatrix);
            try
            {
                foreach (Rune rune in Rune.GetItor(m_Text))
                {
                    ImageTextGlyph glyph = m_Font.GetGlyph(rune);
                    Sprite sprite = glyph != null ? glyph.Sprite : null;
                    float width = GetCharacterWidth(glyph, referenceGlyph, height);
                    if (sprite != null)
                        renderer.DrawQuad(glyph.CreateQuad(new Rect(x, y, width, height), tint));
                    else
                    {
                        // A degenerate transparent quad keeps one quad per character
                        // without sampling the atlas, even for a custom UI shader.
                        renderer.DrawQuad(new Quad(new Rect(x, y, 0f, 0f), Vector4.zero, new Color32(0, 0, 0, 0)));
                    }
                    x += width + m_Spacing;
                }
            }
            finally { renderer.PopMatrix(); }
        }

        private static float GetCharacterWidth(ImageTextGlyph glyph, ImageTextGlyph referenceGlyph, float height)
        {
            ImageTextGlyph widthGlyph = glyph != null && glyph.Sprite != null ? glyph : referenceGlyph;
            return widthGlyph != null ? widthGlyph.GetWidth(height) : height;
        }
    }
}
