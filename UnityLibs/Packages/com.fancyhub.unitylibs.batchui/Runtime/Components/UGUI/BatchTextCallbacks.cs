/*************************************************************************************
 * Author  : cunyu.fan
 * Time    : 2026/12/17
 * Title   : 
 * Desc    : 
*************************************************************************************/


using UnityEngine;

namespace FH.BatchUI
{
    public sealed partial class BatchText
    {
        protected override void OnEnable()
        {
            base.OnEnable();
            InvalidateGenerator();
        }

    }

    public sealed partial class BatchImageNumber
    {
        protected override void OnEnable()
        {
            base.OnEnable();
            StopAnimation();
        }

        protected override void OnDisable()
        {
            if (m_Animating) m_Progress = 1f;
            StopAnimation();
            base.OnDisable();
        }

        private void Update()
        {
            if (!Application.isPlaying || !m_Animating) return;
            AdvanceAnimation(Time.unscaledDeltaTime);
        }

    }
}
