/*************************************************************************************
 * Author  : cunyu.fan
 * Time    : 2026/12/17
 * Title   : 
 * Desc    : 
*************************************************************************************/

using System;
using UnityEngine;

namespace FH.BatchUI
{
    /// <summary>A shared font reference that can be overridden at runtime.</summary>
    [CreateAssetMenu(fileName = "BatchTextFont", menuName = "fancyhub/Batch UI/Text Font")]
    public sealed class BatchTextFont : ScriptableObject
    {
        [SerializeField] private Font m_Font;
        [NonSerialized] private Font m_OverrideFont;
        [NonSerialized] private int m_PlaySession = -1;
        private static int s_PlaySession;

        [NonSerialized] private BatchEventRegistry<BatchText> m_Texts;

        internal void Register(BatchText text)
        {
            if (m_Texts == null) m_Texts = new BatchEventRegistry<BatchText>();
            m_Texts.Add(text);
        }

        internal void Unregister(BatchText text) => m_Texts?.Remove(text);

        /// <summary>The override when set; otherwise the font saved in this asset.</summary>
        public Font GetFont()
        {
            RefreshPlaySession();
            return m_OverrideFont != null ? m_OverrideFont : m_Font;
        }

        /// <summary>Use another font, or pass null to restore the configured font.</summary>
        public void SetOverrideFont(Font font)
        {
            RefreshPlaySession();
            Font previous = GetFont();
            m_OverrideFont = font;
            if (previous != GetFont()) NotifyChanged();
        }

        private void NotifyChanged()
        {
            if (m_Texts == null) return;
            int count = m_Texts.BeginDispatch();
            try
            {
                for (int i = 0; i < count; ++i)
                {
                    BatchText text = m_Texts[i];
                    if (text != null) text.OnFontChanged();
                }
            }
            finally { m_Texts.EndDispatch(); }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void BeginPlaySession() { unchecked { ++s_PlaySession; } }

        private void RefreshPlaySession()
        {
            if (!Application.isPlaying || m_PlaySession == s_PlaySession) return;
            m_PlaySession = s_PlaySession;
            m_OverrideFont = null;
        }

#if UNITY_EDITOR
        private int m_Revision;
        internal int revision => m_Revision;

        private void OnValidate()
        {
            System.Threading.Interlocked.Increment(ref m_Revision);
        }
#endif
    }
}
