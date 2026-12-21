/*************************************************************************************
 * Author  : cunyu.fan
 * Time    : 2026/12/17
 * Title   : 
 * Desc    : 
*************************************************************************************/

using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Sprites;

namespace FH.BatchUI
{
    /// <summary>Maps individual Unicode characters to sprites for BatchImageText.</summary>
    [CreateAssetMenu(fileName = "BatchImageTextFont", menuName = "fancyhub/Batch UI/Image Text Font")]
    public sealed partial class BatchImageTextFont : ScriptableObject
    {
        [Serializable]
        public sealed class GlyphItem
        {
            [SerializeField, Tooltip("One Unicode character, for example 0 or +.")]
            private string m_Character;
            [SerializeField] private Sprite m_Sprite;
            public string character => m_Character;
            public Sprite sprite => m_Sprite;
        }

        [SerializeField] private List<GlyphItem> m_Characters = new List<GlyphItem>();
        private Dictionary<Rune, ImageTextGlyph> m_Lookup;
        private ImageTextGlyph m_FallbackGlyph;
        private float m_DigitAspect;
        internal Sprite fallbackSprite
        {
            get
            {
                EnsureLookup();
                return m_FallbackGlyph != null ? m_FallbackGlyph.Sprite : null;
            }
        }

        internal ImageTextGlyph fallbackGlyph { get { EnsureLookup(); return m_FallbackGlyph; } }

        internal ImageTextGlyph GetGlyph(Rune codepoint)
        {
            EnsureLookup();
            m_Lookup.TryGetValue(codepoint, out ImageTextGlyph glyph);
            return glyph;
        }

        // All rolling numbers using this font share a fixed-width digit cell.
        internal float GetDigitWidth(float height)
        {
            EnsureLookup();
            if (m_DigitAspect <= 0f)
            {
                for (int digit = '0'; digit <= '9'; ++digit)
                    if (m_Lookup.TryGetValue(new Rune(digit), out ImageTextGlyph glyph))
                        m_DigitAspect = Mathf.Max(m_DigitAspect, glyph.GetWidth(1f));
                if (m_DigitAspect <= 0f)
                    m_DigitAspect = m_FallbackGlyph != null ? m_FallbackGlyph.GetWidth(1f) : 1f;
            }
            return height * m_DigitAspect;
        }

        private void EnsureLookup()
        {
            if (m_Lookup != null) return;
            m_Lookup = new Dictionary<Rune, ImageTextGlyph>(m_Characters != null ? m_Characters.Count : 0, Rune.EqualityComparer);
            m_FallbackGlyph = null;
            m_DigitAspect = 0f;
            if (m_Characters == null) return;
            foreach (GlyphItem item in m_Characters)
            {
                if (item == null || string.IsNullOrEmpty(item.character) || item.sprite == null) continue;
                Rune rune = Rune.GetFirstRune(item.character);
                if (rune == Rune.BadRune)
                    continue;
                ImageTextGlyph glyph = new ImageTextGlyph()
                {
                    Sprite = item.sprite
                };
                m_Lookup[rune] = glyph;
                if (m_FallbackGlyph == null) m_FallbackGlyph = glyph;
            }
        }

    }
}
