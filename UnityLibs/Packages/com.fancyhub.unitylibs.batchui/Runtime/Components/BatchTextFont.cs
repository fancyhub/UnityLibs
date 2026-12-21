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
        internal static event Action<BatchTextFont> fontChanged;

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
            if (previous != GetFont()) fontChanged?.Invoke(this);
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
