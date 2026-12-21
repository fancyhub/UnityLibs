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
    /// <summary>A Sprite graphic rendered by a BatchCanvas.</summary>
    [AddComponentMenu("fancyhub/Batch UI/Batch Image")]
    public partial class BatchImage : BatchGraphic
    {
        public enum ImageType { Simple, Sliced, Filled, Circle }
        public enum FillMethod { Horizontal, Vertical, Radial360 }
        public enum FillOrigin { Bottom, Right, Top, Left }

        [Serializable]
        public struct SlicedParam
        {
            public bool fillCenter;
        }

        [Serializable]
        public struct FillParam
        {
            public FillMethod method;
            public FillOrigin origin;
            [Range(0f, 1f)] public float amount;
            public bool clockwise;
        }

        [Serializable]
        public struct CircleParam
        {
            [Range(3, 64)] public int segments;
        }

        [SerializeField] private Sprite m_Sprite;
        [SerializeField] private bool m_PreserveAspect;
        [SerializeField] private ImageType m_Type;
        [SerializeField] private SlicedParam m_SlicedParam = new SlicedParam { fillCenter = true };
        [SerializeField] private FillParam m_FillParam = new FillParam { origin = FillOrigin.Left, amount = 1f, clockwise = true };
        [SerializeField] private CircleParam m_CircleParam = new CircleParam { segments = 32 };

        //// Retain the old serialized fields so existing assets can migrate their values.
        //[SerializeField, HideInInspector] private bool m_FillCenter = true;
        //[SerializeField, HideInInspector] private FillMethod m_FillMethod;
        //[SerializeField, HideInInspector] private FillOrigin m_FillOrigin = FillOrigin.Left;
        //[SerializeField, HideInInspector] private float m_FillAmount = 1f;
        //[SerializeField, HideInInspector] private bool m_Clockwise = true;
        //[SerializeField, HideInInspector] private int m_CircleSegments = 32;
        //[SerializeField, HideInInspector] private int m_ParameterVersion;

        public Sprite sprite
        {
            get => m_Sprite;
            set
            {
                if (m_Sprite == value) return;
                m_Sprite = value;
                SetLayoutDirty();
                SetLayerDirty();
            }
        }

        public bool preserveAspect
        {
            get => m_PreserveAspect;
            set { if (m_PreserveAspect == value) return; m_PreserveAspect = value; SetVerticesDirty(); }
        }

        public ImageType type { get => m_Type; set { if (m_Type == value) return; m_Type = value; SetVerticesDirty(); } }
        public SlicedParam slicedParam
        {
            get => m_SlicedParam;
            set { if (m_SlicedParam.fillCenter == value.fillCenter) return; m_SlicedParam = value; SetVerticesDirty(); }
        }
        public FillParam fillParam
        {
            get => m_FillParam;
            set
            {
                value.amount = Mathf.Clamp01(value.amount);
                if (m_FillParam.method == value.method && m_FillParam.origin == value.origin &&
                    m_FillParam.amount == value.amount && m_FillParam.clockwise == value.clockwise) return;
                m_FillParam = value;
                SetVerticesDirty();
            }
        }
        public CircleParam circleParam
        {
            get => m_CircleParam;
            set { value.segments = Mathf.Clamp(value.segments, 3, 64); if (m_CircleParam.segments == value.segments) return; m_CircleParam = value; SetVerticesDirty(); }
        }
        public bool fillCenter { get => m_SlicedParam.fillCenter; set { if (m_SlicedParam.fillCenter == value) return; m_SlicedParam.fillCenter = value; SetVerticesDirty(); } }
        public FillMethod fillMethod { get => m_FillParam.method; set { if (m_FillParam.method == value) return; m_FillParam.method = value; SetVerticesDirty(); } }
        public FillOrigin fillOrigin { get => m_FillParam.origin; set { if (m_FillParam.origin == value) return; m_FillParam.origin = value; SetVerticesDirty(); } }
        public float fillAmount { get => m_FillParam.amount; set { value = Mathf.Clamp01(value); if (m_FillParam.amount == value) return; m_FillParam.amount = value; SetVerticesDirty(); } }
        public bool clockwise { get => m_FillParam.clockwise; set { if (m_FillParam.clockwise == value) return; m_FillParam.clockwise = value; SetVerticesDirty(); } }
        public int circleSegments { get => m_CircleParam.segments; set { value = Mathf.Clamp(value, 3, 64); if (m_CircleParam.segments == value) return; m_CircleParam.segments = value; SetVerticesDirty(); } }
 

        protected internal override bool TryGetLayerResources(out GraphicLayerDefine resources)
        {
            resources = new GraphicLayerDefine(layerIndex, m_Sprite, assignedMaterial);
            return true;
        }

        protected internal override void Draw(BatchMeshRenderer renderer)
        {
            if (!CanDrawSprite(m_Sprite)) return;
            RectTransform source = rectTransform;
            Rect original = source.rect;
            Rect rect = original;
            Canvas parentCanvas = canvas;
            if (parentCanvas != null && parentCanvas.renderMode != RenderMode.WorldSpace &&
                parentCanvas.scaleFactor != 0f && parentCanvas.pixelPerfect)
                rect = RectTransformUtility.PixelAdjustRect(source, parentCanvas);

            if (m_Type == ImageType.Sliced && m_Sprite != null && m_Sprite.border != Vector4.zero)
            {
                renderer.DrawSliced(source, m_Sprite, rect, original, pixelsPerUnit, color, m_SlicedParam.fillCenter);
                return;
            }

            if (m_PreserveAspect && m_Sprite != null && rect.width > 0f && rect.height > 0f)
            {
                Rect spriteRect = m_Sprite.rect;
                float spriteRatio = spriteRect.width / spriteRect.height;
                if (spriteRatio > rect.width / rect.height)
                {
                    float oldHeight = rect.height;
                    rect.height = rect.width / spriteRatio;
                    rect.y += (oldHeight - rect.height) * source.pivot.y;
                }
                else
                {
                    float oldWidth = rect.width;
                    rect.width = rect.height * spriteRatio;
                    rect.x += (oldWidth - rect.width) * source.pivot.x;
                }
            }

            switch (m_Type)
            {
                case ImageType.Filled:
                    switch (m_FillParam.method)
                    {
                        case FillMethod.Horizontal:
                            renderer.DrawHorizontalFill(source, m_Sprite, rect, color, m_FillParam.amount, m_FillParam.origin == FillOrigin.Right);
                            break;
                        case FillMethod.Vertical:
                            renderer.DrawVerticalFill(source, m_Sprite, rect, color, m_FillParam.amount, m_FillParam.origin == FillOrigin.Top);
                            break;
                        default:
                            renderer.DrawRadialFill(source, m_Sprite, rect, color, m_FillParam.amount, m_FillParam.origin, m_FillParam.clockwise);
                            break;
                    }
                    break;
                case ImageType.Circle:
                    renderer.DrawCircle(source, m_Sprite, rect, color, m_CircleParam.segments);
                    break;
                default: renderer.DrawSprite(m_Sprite, rect, color, source); break;
            }
        }
    }
}
