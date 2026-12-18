/*************************************************************************************
 * Author  : cunyu.fan
 * Time    : 2026/12/17
 * Title   : 
 * Desc    : 
*************************************************************************************/


using UnityEngine;
using UnityEngine.U2D;

namespace FH.BatchUI
{
    public sealed partial class BatchText
    {
        protected override void OnEnable()
        {
            base.OnEnable();
            BatchUIEventDispatcher.Register(this);
            UpdateFontSubscription();
            InvalidateGenerator();
        }

        protected override void OnDisable()
        {
            BatchUIEventDispatcher.Unregister(this);
            if (m_SubscribedFont != null) m_SubscribedFont.Unregister(this);
            m_SubscribedFont = null;
            base.OnDisable();
        }

        internal void OnFontTextureRebuilt(Font rebuiltFont)
        {
            if (currentFont == null || rebuiltFont != currentFont) return;
            InvalidateGenerator();
            SetLayerDirty();
        }
    }

    public sealed partial class BatchImageText
    {
        protected override void OnEnable()
        {
            base.OnEnable();
            BatchUIEventDispatcher.Register(this);
        }

        protected override void OnDisable()
        {
            BatchUIEventDispatcher.Unregister(this);
            base.OnDisable();
        }

        internal void OnAtlasRegistered(SpriteAtlas atlas)
        {
            if (m_Font != null && m_Font.InvalidateAtlas(atlas)) SetLayerDirty();
        }
    }

    public sealed partial class BatchImageNumber
    {
        protected override void OnEnable()
        {
            base.OnEnable();
            StopAnimation();
            BatchUIEventDispatcher.Register(this);
        }

        protected override void OnDisable()
        {
            BatchUIEventDispatcher.Unregister(this);
            if (m_Animating) m_Progress = 1f;
            StopAnimation();
            base.OnDisable();
        }

        private void Update()
        {
            if (!Application.isPlaying || !m_Animating) return;
            AdvanceAnimation(Time.unscaledDeltaTime);
        }

        internal void OnAtlasRegistered(SpriteAtlas atlas)
        {
            if (m_Font != null && m_Font.InvalidateAtlas(atlas)) SetLayerDirty();
        }
    }
}
