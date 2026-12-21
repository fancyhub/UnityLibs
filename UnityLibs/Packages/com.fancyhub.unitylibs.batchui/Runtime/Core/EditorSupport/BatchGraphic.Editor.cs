/*************************************************************************************
 * Author  : cunyu.fan
 * Time    : 2026/12/17
 * Title   : 
 * Desc    : 
*************************************************************************************/

#if UNITY_EDITOR

namespace FH.BatchUI
{
    public abstract partial class BatchGraphic
    {
        private bool m_ValidatePending;

        protected override void OnValidate()
        {
            base.OnValidate();
            // Unity can validate serialized data on an import thread.
            m_ValidatePending = true;
        }

        internal virtual bool ConsumeValidatePending()
        {
            bool pending = m_ValidatePending;
            m_ValidatePending = false;
            return pending;
        }
    }

    public partial class BatchImage
    {
        private volatile bool m_EditorLayoutPending;

        protected override void OnValidate()
        {
            base.OnValidate();
            m_EditorLayoutPending = true;
        }

        private void Update()
        {
            if (!m_EditorLayoutPending) return;
            m_EditorLayoutPending = false;
            SetLayoutDirty();
        }
    }

    public sealed partial class BatchText
    {
        private BatchTextFont m_ObservedFont;
        private int m_FontRevision;

        internal override bool ConsumeValidatePending()
        {
            bool pending = base.ConsumeValidatePending();
            int revision = m_Font != null ? m_Font.revision : 0;
            bool changed = m_ObservedFont != m_Font || m_FontRevision != revision;
            if (pending || changed)
            {
                m_ObservedFont = m_Font;
                m_FontRevision = revision;
                InvalidateGenerator();
            }
            return pending || changed;
        }
    }

    public sealed partial class BatchImageText
    {
        private int m_FontRevision;

        internal override bool ConsumeValidatePending()
        {
            bool changed = BatchImageTextFont.CheckRevision(m_Font, ref m_FontRevision);
            return base.ConsumeValidatePending() || changed;
        }
    }

    public sealed partial class BatchImageNumber
    {
        private int m_FontRevision;

        internal override bool ConsumeValidatePending()
        {
            bool changed = BatchImageTextFont.CheckRevision(m_Font, ref m_FontRevision);
            return base.ConsumeValidatePending() || changed;
        }
    }
}
#endif
