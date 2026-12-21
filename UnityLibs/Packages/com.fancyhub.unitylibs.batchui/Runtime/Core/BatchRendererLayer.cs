/*************************************************************************************
 * Author  : cunyu.fan
 * Time    : 2026/12/17
 * Title   : 
 * Desc    : 
*************************************************************************************/

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.U2D;

namespace FH.BatchUI
{
    // A value copy keeps the active layer state independent of serialized
    // LayerDefinition objects exposed for inspection.
    internal readonly struct RenderLayerDefinition
    {
        public readonly LayerType type;
        public readonly Material material;
        public readonly SpriteAtlas atlas;
        public readonly BatchTextFont font;

        public RenderLayerDefinition(LayerDefinition source)
        {
            type = source != null ? source.type : default;
            material = source != null ? source.material : null;
            atlas = type == LayerType.Atlas ? source.atlas : null;
            font = type == LayerType.Font ? source.font : null;
        }

        public bool IsMatch(in GraphicLayerDefine graphic)
        {
            if (graphic.type != type)
                return false;
            if (graphic.material != null && graphic.material != material)
                return false;

            switch (type)
            {
                case LayerType.Atlas:
                    return atlas != null && graphic.sprite != null && atlas.CanBindTo(graphic.sprite);
                case LayerType.Font:
                    return font != null && font == graphic.font;
                default:
                    return false;
            }
        }
    }



    /// <summary>Runtime state and rendering resources for one BatchCanvas layer.</summary>
    internal sealed class BatchRendererLayer
    {
        internal enum BuildResult
        {
            Complete,
            Retry,
        }

        private const int MaxQuads = 16000;
        public readonly RenderLayerDefinition definition;
        public readonly List<BatchGraphic> graphics = new List<BatchGraphic>();
        public readonly BatchMeshRenderer buffer = new BatchMeshRenderer(32, MaxQuads);
        private readonly CanvasRenderer canvasRenderer;
        public int quadCount;
        public Material sourceMaterial;
        public Texture texture;
        private bool m_NeedsSubmit;
        public bool dirty = true;
        public bool orderDirty = true;
        private bool m_CapacityLimitReported;
        private BatchRendererLayerOrderHelper _OrderHelper;
        private Font _LastFont;

        internal BatchRendererLayer(RenderLayerDefinition settings, CanvasRenderer canvasRenderer)
        {
            definition = settings;
            this.canvasRenderer = canvasRenderer;

            sourceMaterial = definition.material != null ? definition.material : UnityEngine.UI.Graphic.defaultGraphicMaterial;
        }

        internal void MarkDirty() { dirty = true; }
        internal void MarkOrderDirty() { orderDirty = true; dirty = true; }

        internal bool IsMatch(in GraphicLayerDefine graphic)
        {
            var ret = definition.IsMatch(graphic);
            if (ret && definition.type == LayerType.Atlas && texture == null && graphic.sprite != null)
            {
                texture = graphic.sprite.texture;
            }
            return ret;
        }

        internal void BeginReorder()
        {
            _OrderHelper = default;
            if (!orderDirty)
                return;
            _OrderHelper = new BatchRendererLayerOrderHelper(graphics);
        }

        internal void AddReorderedGraphic(BatchGraphic graphic)
        {
            _OrderHelper.Add(graphic);
        }

        internal void FinishReorder()
        {
            _OrderHelper.End();
            orderDirty = false;
        }

        internal void NotifyFontRebuilt(Font font)
        {
            if (definition.type == LayerType.Font && definition.font != null && font != null)
            {
                if (definition.font.GetFont() == font)
                {
                    MarkDirty();
                    if (canvasRenderer != null) canvasRenderer.Clear();
                }
            }
        }

        internal void UpdateRect(Vector2 pivot)
        {
            if (canvasRenderer == null) return;
            var rect = (RectTransform)canvasRenderer.transform;
            rect.pivot = pivot;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        internal void PrepareForRender()
        {
            //只有font 需要
            if (definition.type == LayerType.Font && definition.font != null)
            {
                foreach (BatchGraphic graphic in graphics)
                {
                    if (graphic != null && graphic.isActiveAndEnabled) graphic.PrepareForRender();
                }

                var curFont = definition.font.GetFont();
                if (_LastFont != curFont)
                {
                    _LastFont = curFont;
                    MarkDirty(); //需要重建
                }
            }
        }

        internal BuildResult BuildMesh()
        {
            if (!dirty)
                return BuildResult.Complete;

            m_NeedsSubmit = true;
            if (!buffer.TryResizeForNextFrame())
            {
                quadCount = 0;
                return BuildResult.Retry;
            }


            //Font 模式下, texture 永远要处于更新状态
            if (definition.type == LayerType.Font && definition.font != null)
            {
                Font font = definition.font.GetFont();
                Material fontMaterial = font != null ? font.material : null;
                texture = fontMaterial != null ? fontMaterial.mainTexture : null;
                sourceMaterial = definition.material != null ? definition.material :
                    fontMaterial != null ? fontMaterial : UnityEngine.UI.Graphic.defaultGraphicMaterial;
            }

            // A notification during Draw must survive this build.
            dirty = false;
            buffer.BeginDraw();
            buffer.PushMatrix(canvasRenderer.transform.worldToLocalMatrix);
            try
            {
                foreach (BatchGraphic graphic in graphics)
                {
                    if (dirty) break;
                    if (graphic == null || !graphic.isActiveAndEnabled)
                    {
                        MarkOrderDirty();
                        break;
                    }
                    graphic.ClearDataDirty();
                    graphic.Draw(buffer);
                }
            }
            finally
            {
                buffer.PopMatrix();

            }

            if (dirty)
            {
                quadCount = 0;
                return BuildResult.Retry;
            }
            if (buffer.exceedsLimit)
            {
                if (!m_CapacityLimitReported)
                    Debug.LogError($"BatchCanvas: a layer exceeds the {MaxQuads} quad limit; this layer was skipped.", canvasRenderer.transform.parent.parent);
                m_CapacityLimitReported = true;
                quadCount = 0;
                dirty = false;
                return BuildResult.Complete;
            }
            m_CapacityLimitReported = false;
            if (buffer.overflowed)
            {
                buffer.DeferResize();
                quadCount = 0;
                dirty = true;
                return BuildResult.Retry;
            }
            quadCount = buffer.quadCount;
            dirty = false;
            return BuildResult.Complete;
        }

        internal void SubmitMesh()
        {
            if (dirty || quadCount == 0)
            {
                canvasRenderer.Clear();
                if (!dirty) m_NeedsSubmit = false;
                return;
            }
            if (!m_NeedsSubmit) return;

            canvasRenderer.materialCount = 1;
            canvasRenderer.SetMaterial(sourceMaterial, 0);
            canvasRenderer.SetTexture(texture);
            canvasRenderer.SetMesh(buffer.UpdateMesh());

            m_NeedsSubmit = false;
        }

        internal void Destroy(bool immediate = false)
        {
            buffer.Destroy(immediate);

            if (canvasRenderer != null)
            {
                canvasRenderer.gameObject.SetActive(false);
                if (immediate || !Application.isPlaying)
                    Object.DestroyImmediate(canvasRenderer.gameObject);
                else
                    Object.Destroy(canvasRenderer.gameObject);
            }
        }

        public struct BatchRendererLayerOrderHelper
        {
            private List<BatchGraphic> _GraphicList;
            public int _Index;
            internal BatchRendererLayerOrderHelper(List<BatchGraphic> list)
            {
                _Index = 0;
                _GraphicList = list;
            }

            public void End()
            {
                if (_GraphicList == null)
                    return;

                for (int i = _GraphicList.Count - 1; i >= _Index; --i)
                {
                    _GraphicList.RemoveAt(i);
                }
            }

            public void Add(BatchGraphic graphic)
            {
                if (_GraphicList == null)
                    return;

                if (_Index < _GraphicList.Count)
                {
                    _GraphicList[_Index] = graphic;
                }
                else
                {
                    _GraphicList.Add(graphic);
                }
                _Index++;
            }
        }
    }
}
