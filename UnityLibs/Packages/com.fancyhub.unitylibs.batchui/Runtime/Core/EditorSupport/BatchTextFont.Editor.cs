#if UNITY_EDITOR
namespace FH.BatchUI
{
    public sealed partial class BatchTextFont
    {
        private int m_Revision;
        internal int revision => m_Revision;

        private void OnValidate()
        {
            System.Threading.Interlocked.Increment(ref m_Revision);
        }
    }
}
#endif
