/*************************************************************************************
 * Author  : cunyu.fan
 * Time    : 2026/12/17
 * Title   : 
 * Desc    : 
*************************************************************************************/

using System;
using System.Collections;
using System.Collections.Generic;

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

}
