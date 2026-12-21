/*************************************************************************************
 * Author  : cunyu.fan
 * Time    : 2026/12/17
 * Title   : 
 * Desc    : 
*************************************************************************************/

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.U2D;
#if ENABLE_PROFILER
using Unity.Profiling;
#endif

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
#if ENABLE_PROFILER
        private static readonly ProfilerMarker BuildMarker = new ProfilerMarker("BatchUI.Layer.Build");
        private static readonly ProfilerMarker DrawMarker = new ProfilerMarker("BatchUI.Layer.Draw");
        private static readonly ProfilerMarker ResizeMarker = new ProfilerMarker("BatchUI.Layer.ResizeBuffer");
        private static readonly ProfilerMarker SubmitMarker = new ProfilerMarker("BatchUI.Layer.Submit");
#endif
        private const int MaxQuads = 16000;
        private readonly BatchCanvas owner;
        public readonly RenderLayerDefinition definition;
        public readonly List<BatchGraphic> graphics = new List<BatchGraphic>();
        public readonly BatchMeshRenderer buffer = new BatchMeshRenderer(32, MaxQuads);
        private readonly CanvasRenderer canvasRenderer;
        public Material sourceMaterial;
        public Texture texture;
        public bool dirty = true;
        public bool orderDirty = true;
        private bool m_CapacityLimitReported;
        private Font _LastFont;

        internal BatchRendererLayer(BatchCanvas owner, RenderLayerDefinition settings, CanvasRenderer canvasRenderer)
        {
            this.owner = owner;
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

        internal void NotifyFontRebuilt(Font font)
        {
            if (definition.type == LayerType.Font && definition.font != null && font != null)
            {
                if (definition.font.GetFont() == font)
                    MarkDirty();
            }
        }

        internal void RefreshFont()
        {
            if (definition.type == LayerType.Font && definition.font != null)
            {
                var curFont = definition.font.GetFont();
                if (_LastFont != curFont)
                {
                    _LastFont = curFont;
                    MarkDirty(); //需要重建
                }
            }
        }

        internal void BuildMesh()
        {
            if (!dirty || orderDirty)
                return;
#if ENABLE_PROFILER
            using var sample = BuildMarker.Auto();
#endif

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
#if ENABLE_PROFILER
                using var drawSample = DrawMarker.Auto();
#endif
                foreach (BatchGraphic graphic in graphics)
                {
                    // Draw callbacks can invalidate the layer or destroy its owner.
                    if (dirty) break;
                    if (graphic == null || !graphic.isActiveAndEnabled)
                    {
                        MarkOrderDirty();
                        break;
                    }
                    graphic.ClearDataDirty();
                    var previous = owner.BeginGraphicCallback(BatchCanvas.GraphicCallbackPhase.Draw, graphic);
                    try { graphic.Draw(buffer); }
                    finally { owner.EndGraphicCallback(previous); }
                }
            }
            catch
            {
                dirty = true;
                throw;
            }
            finally
            {
                buffer.PopMatrix();
            }

            if (dirty) return;
            if (buffer.exceedsLimit)
            {
                if (!m_CapacityLimitReported)
                    Debug.LogError($"BatchCanvas: a layer exceeds the {MaxQuads} quad limit; this layer was skipped.", canvasRenderer.transform.parent.parent);
                m_CapacityLimitReported = true;
                canvasRenderer.Clear();
                return;
            }
            m_CapacityLimitReported = false;
            if (buffer.overflowed)
            {
#if ENABLE_PROFILER
                using var resizeSample = ResizeMarker.Auto();
#endif
                buffer.ResizeForNextBuild();
                dirty = true;
                return;
            }
            if (buffer.quadCount == 0)
            {
                canvasRenderer.Clear();
                return;
            }
            try
            {
#if ENABLE_PROFILER
                using var submitSample = SubmitMarker.Auto();
#endif
                canvasRenderer.materialCount = 1;
                canvasRenderer.SetMaterial(sourceMaterial, 0);
                canvasRenderer.SetTexture(texture);
                canvasRenderer.SetMesh(buffer.UpdateMesh());
            }
            catch
            {
                dirty = true;
                throw;
            }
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
    }
}
