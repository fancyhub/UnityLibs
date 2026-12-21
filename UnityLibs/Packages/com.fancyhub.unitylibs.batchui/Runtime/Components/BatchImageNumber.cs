/*************************************************************************************
 * Author  : cunyu.fan
 * Time    : 2026/12/17
 * Title   : 
 * Desc    : 
*************************************************************************************/


using System;
using UnityEngine;
using UnityEngine.Serialization;

namespace FH.BatchUI
{
    /// <summary>Sprite integer with a manually previewable transition and optional rolling digits.</summary>
    [AddComponentMenu("fancyhub/Batch UI/Batch Image Number")]
    public sealed partial class BatchImageNumber : BatchGraphic
    {
        public enum HorizontalAlignment { Left, Center, Right }

        [SerializeField] private BatchImageTextFont m_Font;
        [SerializeField, Tooltip("Initial value used for the progress preview.")]
        private int m_FromValue;
        [SerializeField, FormerlySerializedAs("m_Value"), Tooltip("Destination value used for the progress preview.")]
        private int m_TargetValue;
        [SerializeField, Range(0f, 1f), Tooltip("Preview a fixed point in the transition.")]
        private float m_Progress = 1f;
        [SerializeField, Tooltip("Show rolling digit pages instead of an interpolated integer.")]
        private bool m_PageFlip;
        [SerializeField, Min(0f)] private float m_CharacterHeight = 32f;
        [SerializeField] private float m_Spacing;
        [SerializeField] private HorizontalAlignment m_Alignment = HorizontalAlignment.Center;

        private double[] m_StartWheels;
        private bool m_UseStartWheels;
        private int m_RuntimeDigits;
        private float m_Elapsed;
        private float m_AnimationDuration;
        private bool m_Animating;

        public BatchImageTextFont config
        {
            get => m_Font;
            set
            {
                if (m_Font == value) return;
                m_Font = value;
                SetLayerDirty();
            }
        }

        public int value { get => m_TargetValue; set => SetValue(value, false, 0f); }
        public int fromValue { get => m_FromValue; set { if (m_FromValue == value && !m_Animating) return; m_FromValue = value; StopAnimation(); SetVerticesDirty(); } }
        public int targetValue { get => m_TargetValue; set { if (m_TargetValue == value && !m_Animating) return; m_TargetValue = value; StopAnimation(); SetVerticesDirty(); } }
        public float progress { get => m_Progress; set { value = Mathf.Clamp01(value); if (m_Progress == value && !m_Animating) return; m_Progress = value; StopAnimation(); SetVerticesDirty(); } }
        public bool pageFlip { get => m_PageFlip; set { if (m_PageFlip == value && !m_Animating) return; m_PageFlip = value; StopAnimation(); SetVerticesDirty(); } }
        public float characterHeight { get => m_CharacterHeight; set { value = Mathf.Max(0f, value); if (m_CharacterHeight == value) return; m_CharacterHeight = value; SetVerticesDirty(); } }
        public float spacing { get => m_Spacing; set { if (m_Spacing == value) return; m_Spacing = value; SetVerticesDirty(); } }
        public HorizontalAlignment alignment { get => m_Alignment; set { if (m_Alignment == value) return; m_Alignment = value; SetVerticesDirty(); } }
        public bool isAnimating => m_Animating;

        /// <summary>Transitions from the displayed value in Play mode; non-positive time displays the destination immediately.</summary>
        public void SetValue(int destination, bool pageFlip, float animationTime)
        {
            if (!isActiveAndEnabled || !Application.isPlaying || animationTime <= 0f || !float.IsFinite(animationTime))
            {
                if (!m_Animating && m_Progress == 1f && m_FromValue == destination &&
                    m_TargetValue == destination && m_PageFlip == pageFlip) return;
                m_FromValue = destination;
                m_TargetValue = destination;
                m_Progress = 1f;
                m_PageFlip = pageFlip;
                StopAnimation();
                SetVerticesDirty();
                return;
            }

            float previousProgress = Mathf.Clamp01(m_Progress);
            int displayed = GetDisplayedValue(previousProgress);
            bool captureWheels = pageFlip && m_PageFlip && previousProgress < 1f;
            int previousDigits = m_PageFlip && previousProgress < 1f
                ? GetTransitionDigitCount() : CountDigits(Math.Abs((double)displayed));
            if (captureWheels)
            {
                if (m_StartWheels == null) m_StartWheels = new double[10];
                double divisor = 1d;
                for (int i = 0; i < m_StartWheels.Length; ++i)
                {
                    m_StartWheels[i] = GetWheelPosition(i, divisor, previousProgress);
                    divisor *= 10d;
                }
            }
            m_FromValue = displayed;
            m_TargetValue = destination;
            m_Progress = 0f;
            m_PageFlip = pageFlip;
            m_UseStartWheels = captureWheels;
            m_RuntimeDigits = Math.Max(previousDigits, CountDigits(Math.Abs((double)destination)));
            m_Elapsed = 0f;
            m_AnimationDuration = animationTime;
            m_Animating = true;
            SetVerticesDirty();
        }

        private void AdvanceAnimation(float deltaTime)
        {
            m_Elapsed += deltaTime;
            m_Progress = Mathf.Clamp01(m_Elapsed / m_AnimationDuration);
            if (m_Progress >= 1f) { m_Progress = 1f; StopAnimation(); }
            SetVerticesDirty();
        }

        private void StopAnimation()
        {
            m_Animating = false;
            m_UseStartWheels = false;
        }

        private int GetDisplayedValue(float progress)
        {
            double value = m_FromValue + ((double)m_TargetValue - m_FromValue) * progress;
            return (int)Math.Round(value, MidpointRounding.AwayFromZero);
        }

        private int GetTransitionDigitCount()
        {
            int count = Math.Max(CountDigits(Math.Abs((double)m_FromValue)), CountDigits(Math.Abs((double)m_TargetValue)));
            return m_UseStartWheels ? Math.Max(count, m_RuntimeDigits) : count;
        }

        private double GetWheelPosition(int place, double divisor, float progress)
        {
            double from = m_UseStartWheels ? m_StartWheels[place] : Math.Floor(Math.Abs((double)m_FromValue) / divisor);
            double to = Math.Floor(Math.Abs((double)m_TargetValue) / divisor);
            bool crossesZero = (m_FromValue < 0 && m_TargetValue > 0) || (m_FromValue > 0 && m_TargetValue < 0);
            if (!crossesZero) return from + (to - from) * progress;

            double zeroProgress = Math.Abs((double)m_FromValue) / (Math.Abs((double)m_FromValue) + Math.Abs((double)m_TargetValue));
            if (progress < zeroProgress) return from * (1d - progress / zeroProgress);
            return to * ((progress - zeroProgress) / (1d - zeroProgress));
        }

        protected internal override bool TryGetLayerResources(out GraphicLayerDefine resources)
        {
            resources = new GraphicLayerDefine(layerIndex, m_Font != null ? m_Font.fallbackSprite : null, assignedMaterial);
            return true;
        }

        protected internal override void Draw(BatchMeshRenderer renderer)
        {
            if (m_Font == null || !CanDrawSprite(m_Font.fallbackSprite)) return;
            float height = Mathf.Max(0f, m_CharacterHeight);
            float progress = Mathf.Clamp01(m_Progress);
            bool showPages = m_PageFlip && progress < 1f;
            double current = showPages ? m_FromValue + ((double)m_TargetValue - m_FromValue) * progress : GetDisplayedValue(progress);
            double magnitude = Math.Abs(current);
            int digitCount = showPages ? GetTransitionDigitCount() : CountDigits(magnitude);

            ImageTextGlyph reference = m_Font.fallbackGlyph;
            float digitWidth = m_Font.GetDigitWidth(height);
            bool showSign = current < 0d;
            ImageTextGlyph sign = showSign ? GetGlyph('-') : null;
            float signWidth = showSign ? GetWidth(sign != null && sign.Sprite != null ? sign : reference, height) : 0f;
            int characterCount = digitCount + (showSign ? 1 : 0);
            float totalWidth = digitCount * digitWidth + signWidth + Math.Max(0, characterCount - 1) * m_Spacing;
            Rect rect = rectTransform.rect;
            float x = m_Alignment == HorizontalAlignment.Left ? rect.xMin :
                m_Alignment == HorizontalAlignment.Right ? rect.xMax - totalWidth : rect.center.x - totalWidth * 0.5f;
            float bottom = rect.center.y - height * 0.5f;

            renderer.PushMatrix(transform.localToWorldMatrix);
            try
            {
                if (showSign)
                {
                    DrawSpriteOrEmpty(renderer, sign, new Rect(x, bottom, signWidth, height), bottom, bottom + height);
                    x += signWidth + m_Spacing;
                }
                double divisor = Math.Pow(10d, digitCount - 1);
                for (int place = digitCount - 1; place >= 0; --place)
                {
                    double scaled = showPages ? GetWheelPosition(place, divisor, progress) : Math.Floor(magnitude / divisor);
                    long whole = (long)Math.Floor(scaled);
                    float fraction = (float)(scaled - whole);
                    int digit = (int)(whole % 10);
                    bool leading = place > 0 && whole == 0;
                    ImageTextGlyph currentGlyph = !leading ? GetGlyph('0' + digit) : null;
                    DrawDigit(renderer, currentGlyph, reference, x, bottom, digitWidth, height, fraction * height);

                    if (fraction > 0f)
                    {
                        ImageTextGlyph nextGlyph = GetGlyph('0' + (digit + 1) % 10);
                        DrawDigit(renderer, nextGlyph, reference, x, bottom, digitWidth, height, (fraction - 1f) * height);
                    }
                    x += digitWidth + m_Spacing;
                    divisor /= 10d;
                }
            }
            finally { renderer.PopMatrix(); }
        }

        private ImageTextGlyph GetGlyph(int codepoint)
        {
            return m_Font.GetGlyph(new Rune(codepoint));
        }

        private static float GetWidth(ImageTextGlyph glyph, float height)
        {
            return glyph != null ? glyph.GetWidth(height) : height;
        }

        private void DrawDigit(BatchMeshRenderer renderer, ImageTextGlyph glyph, ImageTextGlyph reference, float x, float bottom,
            float cellWidth, float height, float offsetY)
        {
            float width = GetWidth(glyph != null && glyph.Sprite != null ? glyph : reference, height);
            Rect glyphRect = new Rect(x + (cellWidth - width) * 0.5f, bottom + offsetY, width, height);
            DrawSpriteOrEmpty(renderer, glyph, glyphRect, bottom, bottom + height);
        }

        private void DrawSpriteOrEmpty(BatchMeshRenderer renderer, ImageTextGlyph glyph, Rect glyphRect, float bottom, float top)
        {
            if (glyph != null && glyph.Sprite != null)
            {
                Color32 tint = color;
                renderer.DrawQuadVerticalClipped(glyph.CreateQuad(glyphRect, tint), bottom, top, tint);
            }
            else
                renderer.DrawQuad(new Quad(new Rect(glyphRect.x, bottom, 0f, 0f), Vector4.zero, new Color32(0, 0, 0, 0)));
        }

        private static int CountDigits(double magnitude)
        {
            int count = 1;
            while (magnitude >= 10d) { magnitude /= 10d; ++count; }
            return count;
        }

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
