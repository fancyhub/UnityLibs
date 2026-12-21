/*************************************************************************************
 * Author  : cunyu.fan
 * Time    : 2026/12/17
 * Title   : 
 * Desc    : 
*************************************************************************************/

using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
#if ENABLE_PROFILER
using Unity.Profiling;
#endif

namespace FH.BatchUI
{
    /// <summary>Legacy Unity Font text rendered by a BatchCanvas.</summary>
    [AddComponentMenu("fancyhub/Batch UI/Batch Text")]
    public sealed partial class BatchText : BatchGraphic
    {
#if ENABLE_PROFILER
        private static readonly ProfilerMarker RequestCharactersMarker = new ProfilerMarker("BatchUI.Text.RequestCharacters");
        private static readonly ProfilerMarker PopulateMarker = new ProfilerMarker("BatchUI.Text.Populate");
#endif
        [SerializeField] private BatchTextFont m_Font;
        [SerializeField, TextArea(3, 10)] private string m_Text = "";
        [SerializeField, Min(1)] private int m_FontSize = 14;
        [SerializeField] private FontStyle m_FontStyle = FontStyle.Normal;
        [SerializeField] private TextAnchor m_Alignment = TextAnchor.UpperLeft;
        [SerializeField] private HorizontalWrapMode m_HorizontalOverflow = HorizontalWrapMode.Wrap;
        [SerializeField] private VerticalWrapMode m_VerticalOverflow = VerticalWrapMode.Truncate;
        [SerializeField, Min(0f)] private float m_LineSpacing = 1f;
        [SerializeField] private bool m_RichText;

        private TextGenerator m_Generator;
        private bool m_Generating;
        private bool m_InvalidateAfterGeneration;
        private int m_FontTextureRevision = -1;
        private Font m_GeneratedFont;

        public BatchTextFont font
        {
            get => m_Font;
            set
            {
                if (m_Font == value) return;
                m_Font = value;
                OnFontChanged();
            }
        }
        private Font currentFont => m_Font != null ? m_Font.GetFont() : null;
        private int fontTextureRevision => batchCanvas != null ? batchCanvas.fontTextureRevision : 0;
        public string text { get => m_Text; set { if (m_Text == value) return; m_Text = value; InvalidateGenerator(); SetVerticesDirty(); } }
        public int fontSize { get => m_FontSize; set { value = Mathf.Max(1, value); if (m_FontSize == value) return; m_FontSize = value; InvalidateGenerator(); SetVerticesDirty(); } }
        public FontStyle fontStyle { get => m_FontStyle; set { if (m_FontStyle == value) return; m_FontStyle = value; InvalidateGenerator(); SetVerticesDirty(); } }
        public TextAnchor alignment { get => m_Alignment; set { if (m_Alignment == value) return; m_Alignment = value; SetVerticesDirty(); } }
        public HorizontalWrapMode horizontalOverflow { get => m_HorizontalOverflow; set { if (m_HorizontalOverflow == value) return; m_HorizontalOverflow = value; SetVerticesDirty(); } }
        public VerticalWrapMode verticalOverflow { get => m_VerticalOverflow; set { if (m_VerticalOverflow == value) return; m_VerticalOverflow = value; SetVerticesDirty(); } }
        public float lineSpacing { get => m_LineSpacing; set { value = Mathf.Max(0f, value); if (m_LineSpacing == value) return; m_LineSpacing = value; SetVerticesDirty(); } }
        public bool richText { get => m_RichText; set { if (m_RichText == value) return; m_RichText = value; InvalidateGenerator(); SetVerticesDirty(); } }

        // Font materials sample the font atlas as an alpha mask.
        protected override Material defaultMaterial
        {
            get
            {
                Font font = currentFont;
                Material fontMaterial = font != null ? font.material : null;
                return fontMaterial != null ? fontMaterial : base.defaultMaterial;
            }
        }

        private void InvalidateGenerator()
        {
            if (m_Generating) { m_InvalidateAfterGeneration = true; return; }
            if (m_Generator != null) m_Generator.Invalidate();
        }

        internal void OnFontChanged()
        {
            InvalidateGenerator();
            SetLayerDirty();
        }

        internal override void OnBatchCanvasChanged() => InvalidateGenerator();

        protected internal override bool TryGetLayerResources(out GraphicLayerDefine resources)
        {
            resources = new GraphicLayerDefine(layerIndex, m_Font, assignedMaterial);
            return true;
        }

        protected internal override void PrepareForRender()
        {
            base.PrepareForRender();
            Font font = currentFont;
            if (font == null || !font.dynamic || string.IsNullOrEmpty(m_Text)) return;
            int pixelSize = Mathf.Max(1, Mathf.RoundToInt(Mathf.Max(1, m_FontSize) * GetPixelsPerUnit()));
#if ENABLE_PROFILER
            using var sample = RequestCharactersMarker.Auto();
#endif
            font.RequestCharactersInTexture(m_Text, pixelSize, m_FontStyle);
        }

        private float GetPixelsPerUnit()
        {
            Canvas parent = canvas;
            if (parent == null) return 1f;
            Font font = currentFont;
            if (font == null || font.dynamic) return parent.scaleFactor > 0f ? parent.scaleFactor : 1f;
            return m_FontSize > 0 && font.fontSize > 0 ? font.fontSize / (float)m_FontSize : 1f;
        }

        private TextGenerationSettings GetGenerationSettings(float pixelsPerUnit)
        {
            Font font = currentFont;
            TextGenerationSettings settings = new TextGenerationSettings
            {
                font = font,
                color = color,
                fontSize = font != null && font.dynamic ? Mathf.Max(1, m_FontSize) : 0,
                fontStyle = m_FontStyle,
                scaleFactor = pixelsPerUnit,
                textAnchor = m_Alignment,
                generationExtents = rectTransform.rect.size,
                pivot = rectTransform.pivot,
                richText = m_RichText,
                lineSpacing = Mathf.Max(0f, m_LineSpacing),
                horizontalOverflow = m_HorizontalOverflow,
                verticalOverflow = m_VerticalOverflow,
                resizeTextForBestFit = false,
                updateBounds = false,
                alignByGeometry = false
            };
            return settings;
        }

        protected internal override void Draw(BatchMeshRenderer renderer)
        {
            Font font = currentFont;
            if (font == null || string.IsNullOrEmpty(m_Text)) return;
            if (m_Generator == null) m_Generator = new TextGenerator();
            int revision = fontTextureRevision;
            if (m_FontTextureRevision != revision || m_GeneratedFont != font)
            {
                m_Generator.Invalidate();
                m_FontTextureRevision = revision;
                m_GeneratedFont = font;
            }
            float pixelsPerUnit = GetPixelsPerUnit();
            TextGenerationSettings settings = GetGenerationSettings(pixelsPerUnit);
            m_Generating = true;
            try
            {
                bool populated;
#if ENABLE_PROFILER
                using (PopulateMarker.Auto())
#endif
                {
                    populated = m_Generator.Populate(m_Text, settings);
                }
                if (!populated) return;
                IList<UIVertex> vertices = m_Generator.verts;
                int vertexCount = vertices.Count - vertices.Count % 4;
                // Some Unity versions append a degenerate sentinel quad.
                while (vertexCount >= 4 && IsDegenerate(vertices, vertexCount - 4)) vertexCount -= 4;
                if (vertexCount == 0) return;

                float unitsPerPixel = 1f / pixelsPerUnit;
                Vector2 first = new Vector2(vertices[0].position.x, vertices[0].position.y) * unitsPerPixel;
                Vector2 roundingOffset = Vector2.zero;
                Canvas parent = canvas;
                if (parent != null && parent.renderMode != RenderMode.WorldSpace && parent.pixelPerfect && parent.scaleFactor != 0f)
                    roundingOffset = RectTransformUtility.PixelAdjustPoint(first, transform, parent) - first;

                Span<Quad> quads = stackalloc Quad[Math.Min(64, vertexCount / 4)];
                int count = 0;
                renderer.PushMatrix(transform.localToWorldMatrix);
                try
                {
                    for (int i = 0; i < vertexCount; i += 4)
                    {
                        quads[count++] = new Quad(ToPoint(vertices[i], unitsPerPixel, roundingOffset),
                            ToPoint(vertices[i + 1], unitsPerPixel, roundingOffset),
                            ToPoint(vertices[i + 2], unitsPerPixel, roundingOffset),
                            ToPoint(vertices[i + 3], unitsPerPixel, roundingOffset));
                        if (count == quads.Length) { renderer.DrawQuads(quads); count = 0; }
                    }
                    if (count > 0) renderer.DrawQuads(quads.Slice(0, count));
                }
                finally { renderer.PopMatrix(); }
            }
            finally
            {
                m_Generating = false;
                if (m_InvalidateAfterGeneration || m_FontTextureRevision != fontTextureRevision ||
                    m_GeneratedFont != currentFont)
                {
                    m_InvalidateAfterGeneration = false;
                    m_Generator.Invalidate();
                }
            }
        }

        private static QuadVetex ToPoint(UIVertex vertex, float unitsPerPixel, Vector2 offset)
        {
            Vector2 position = new Vector2(vertex.position.x * unitsPerPixel + offset.x, vertex.position.y * unitsPerPixel + offset.y);
            return new QuadVetex(position, new Vector2(vertex.uv0.x, vertex.uv0.y), vertex.color);
        }

        private static bool IsDegenerate(IList<UIVertex> vertices, int start)
        {
            Vector3 first = vertices[start].position;
            for (int i = start + 1; i < start + 4; ++i)
            {
                Vector3 position = vertices[i].position;
                if (position.x != first.x || position.y != first.y || position.z != first.z) return false;
            }
            return true;
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            InvalidateGenerator();
        }

    }
}
