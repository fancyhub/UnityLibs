/*************************************************************************************
 * Author  : cunyu.fan
 * Time    : 2026/12/17
 * Title   : 
 * Desc    : 
*************************************************************************************/

using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Sprites;
using UnityEngine.U2D;

namespace FH.BatchUI
{
    public struct Rune : IEquatable<Rune>
    {
        /// <summary>
        /// The Unicode character �.
        /// </summary>
        /// <remarks>This character is used to stand-in for characters that can't be rendered.</remarks>
        /// <value>The Unicode character �.</value>
        public static readonly Rune ReplacementCharacter = new Rune(0xFFFD);

        /// <summary>
        /// The null rune value.
        /// </summary>
        /// <remarks>In this package, the "bad rune" is used as a null character. It represents no valid code point.</remarks>
        /// <value>The null rune value.</value>
        public static readonly Rune BadRune = new Rune(0);

        public readonly int codepoint;
        public Rune(int codepoint)
        {
            this.codepoint = codepoint;
        }

        public static explicit operator Rune(char codepoint) => new Rune(codepoint);

        /// <summary>
        /// Returns true if a rune is a numerical digit character.
        /// </summary>
        /// <param name="r">The rune.</param>
        /// <returns>True if the rune is a numerical digit character.</returns>
        public bool IsDigit(Rune r)
        {
            return r.codepoint >= '0' && r.codepoint <= '9';
        }

        /// <summary>
        /// Returns the number of bytes required to encode this rune as UTF-8.
        /// </summary>
        /// <returns>The number of bytes required to encode this rune as UTF-8. If the rune's codepoint
        /// is invalid, returns 4 (the maximum possible encoding length).</returns>
        public int LengthInUtf8Bytes()
        {
            if (codepoint < 0)
                return 4; // invalid codepoint
            if (codepoint <= 0x7F)
                return 1;
            if (codepoint <= 0x7FF)
                return 2;
            if (codepoint <= 0xFFFF)
                return 3;
            if (codepoint <= 0x1FFFFF)
                return 4;
            // invalid codepoint, max size.
            return 4;
        }

        public static IEqualityComparer<Rune> EqualityComparer = new RuneEqualityComparer();

        private class RuneEqualityComparer : IEqualityComparer<Rune>
        {
            public bool Equals(Rune x, Rune y)
            {
                return x.codepoint == y.codepoint;
            }

            public int GetHashCode(Rune obj)
            {
                return obj.codepoint;
            }
        }

        public static RuneEnumerable GetItor(string text)
        {
            return new RuneEnumerable(text);
        }

        public static int GetRunes(string text, List<Rune> out_list)
        {
            int count = 0;
            foreach (Rune rune in GetItor(text)) { out_list.Add(rune); ++count; }
            return count;
        }

        public static Rune GetFirstRune(string text)
        {
            if (string.IsNullOrEmpty(text))
                return BadRune;

            int index = 0;
            if (_TryReadCharacter(text, ref index, out int codepoint))
                return new Rune(codepoint);
            return BadRune;
        }

        public struct RuneEnumerable : IEnumerable<Rune>
        {
            private readonly string _Text;
            internal RuneEnumerable(string text)
            {
                _Text = text;
            }

            public Enumerator GetEnumerator()
            {
                return new Enumerator(_Text);
            }

            IEnumerator<Rune> IEnumerable<Rune>.GetEnumerator()
            {
                Enumerator ret = GetEnumerator();
                return ret;
            }

            IEnumerator IEnumerable.GetEnumerator()
            {
                Enumerator ret = GetEnumerator();
                return ret;
            }

            public struct Enumerator : IEnumerator<Rune>
            {
                private readonly string _Text;
                private int _Index;
                private Rune _Current;
                private bool _HasCurrent;

                internal Enumerator(string text)
                {
                    _Text = text;
                    _Index = 0;
                    _Current = default;
                    _HasCurrent = false;
                }
                public Rune Current => _HasCurrent ? _Current : throw new InvalidOperationException("The enumerator is not positioned on a rune.");

                object IEnumerator.Current => Current;

                public void Dispose()
                {
                }

                public bool MoveNext()
                {
                    if (_Text == null || _Index >= _Text.Length)
                    {
                        _HasCurrent = false;
                        return false;
                    }

                    _Current = _TryReadCharacter(_Text, ref _Index, out int codepoint) ? new Rune(codepoint) : ReplacementCharacter;
                    _HasCurrent = true;
                    return true;
                }

                public void Reset()
                {
                    _Index = 0;
                    _Current = default;
                    _HasCurrent = false;
                }
            }
        }

        private static bool _TryReadCharacter(string text, ref int index, out int codepoint)
        {
            char first = text[index++];
            if (!char.IsSurrogate(first)) { codepoint = first; return true; }
            if (char.IsHighSurrogate(first) && index < text.Length && char.IsLowSurrogate(text[index]))
            {
                codepoint = char.ConvertToUtf32(first, text[index++]);
                return true;
            }
            codepoint = 0;
            return false;
        }

        public bool Equals(Rune other)
        {
            return codepoint == other.codepoint;
        }

        public override bool Equals(object obj)
        {
            return obj is Rune other && Equals(other);
        }

        public override int GetHashCode()
        {
            return codepoint;
        }

        public static bool operator ==(Rune a, Rune b) { return a.codepoint == b.codepoint; }
        public static bool operator !=(Rune a, Rune b) { return a.codepoint != b.codepoint; }
    }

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

    /// <summary>Maps individual Unicode characters to sprites for BatchImageText.</summary>
    [CreateAssetMenu(fileName = "BatchImageTextFont", menuName = "FancyHub/Batch UI/Image Text Font")]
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

        // Other glyphs are allowed to use different sprites, so check every
        // configured sprite rather than only the one used for layer matching.
        internal bool InvalidateAtlas(SpriteAtlas atlas)
        {
            if (atlas == null || m_Characters == null) return false;
            foreach (GlyphItem item in m_Characters)
            {
                if (item == null || item.sprite == null || !atlas.CanBindTo(item.sprite)) continue;
                if (m_Lookup != null)
                    foreach (ImageTextGlyph glyph in m_Lookup.Values) glyph.Invalidate();
                m_DigitAspect = 0f;
                return true;
            }
            return false;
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
