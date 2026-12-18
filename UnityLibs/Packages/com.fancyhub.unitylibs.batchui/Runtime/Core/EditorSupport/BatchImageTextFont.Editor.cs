/*************************************************************************************
 * Author  : cunyu.fan
 * Time    : 2026/12/17
 * Title   : 
 * Desc    : 
*************************************************************************************/

#if UNITY_EDITOR

namespace FH.BatchUI
{
    public sealed partial class BatchImageTextFont
    {
        private int m_Revision;

        internal static bool CheckRevision(BatchImageTextFont font, ref int previous)
        {
            int revision = font != null ? font.m_Revision : 0;
            if (revision == previous) return false;
            previous = revision;
            return true;
        }

        private void OnEnable()
        {
            UnityEditor.EditorApplication.projectChanged -= OnProjectChanged;
            UnityEditor.EditorApplication.projectChanged += OnProjectChanged;
        }

        private void OnDisable()
        {
            UnityEditor.EditorApplication.projectChanged -= OnProjectChanged;
        }

        private void OnProjectChanged()
        {
            m_Lookup = null;
            m_FallbackGlyph = null;
            unchecked { ++m_Revision; }
        }

        private void OnValidate() => OnProjectChanged();
    }
}
#endif
