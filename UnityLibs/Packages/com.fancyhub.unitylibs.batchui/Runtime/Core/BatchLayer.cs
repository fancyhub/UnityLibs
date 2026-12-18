/*************************************************************************************
 * Author  : cunyu.fan
 * Time    : 2026/12/17
 * Title   : 
 * Desc    : 
*************************************************************************************/

using System.Collections.Generic;
using UnityEngine;

namespace FH.BatchUI
{
    /// <summary>Runtime state and rendering resources for one BatchCanvas layer.</summary>
    internal sealed class BatchLayer
    {
        internal enum BuildResult { Complete, Retry, Interrupted }

        private const int MaxQuads = 16000;
        public readonly BatchCanvas.LayerSettings definition;
        public readonly List<BatchGraphic> graphics = new List<BatchGraphic>();
        public readonly BatchMeshRenderer buffer = new BatchMeshRenderer(32, MaxQuads);
        internal readonly BatchLayerRenderer output;
        public int quadCount;
        public Material sourceMaterial;
        public Texture texture;
        private bool m_NeedsSubmit;
        public bool dirty = true;
        public bool orderDirty = true;
        private bool m_CapacityLimitReported;

        internal BatchLayer(BatchCanvas.LayerSettings settings, BatchLayerRenderer output)
        {
            definition = settings;
            this.output = output;
        }

        internal void MarkDirty() { dirty = true; }
        internal void MarkOrderDirty() { orderDirty = true; dirty = true; }

        internal bool IsMatch(in BatchGraphic.LayerResources resources)
        {
            if (resources.type != definition.type) return false;
            if (resources.material != null && resources.material != definition.material) return false;
            switch (resources.type)
            {
                case BatchCanvas.LayerType.Atlas:
                    return definition.atlas != null && resources.sprite != null && definition.atlas.CanBindTo(resources.sprite);
                case BatchCanvas.LayerType.Font:
                    return definition.font != null && definition.font == resources.font;
                default:
                    return false;
            }
        }

        internal void BeginReorder()
        {
            if (!orderDirty) return;
            graphics.Clear();
        }

        internal void AddReorderedGraphic(BatchGraphic graphic)
        {
            if (orderDirty) graphics.Add(graphic);
        }

        internal void FinishReorder() { orderDirty = false; }

        internal BuildResult Build(BatchCanvasCore core)
        {
            if (!dirty) return BuildResult.Complete;
            m_NeedsSubmit = true;
            if (!buffer.TryResizeForNextFrame())
            {
                quadCount = 0;
                return BuildResult.Retry;
            }
            sourceMaterial = null;
            texture = null;
            if (graphics.Count > 0 && graphics[0].TryGetLayerResources(out BatchGraphic.LayerResources resources))
            {
                sourceMaterial = definition.material != null ? definition.material : graphics[0].material;
                if (resources.type == BatchCanvas.LayerType.Atlas)
                    texture = resources.sprite != null ? resources.sprite.texture : Texture2D.whiteTexture;
                else if (resources.type == BatchCanvas.LayerType.Font && resources.font != null)
                {
                    Font font = resources.font.GetFont();
                    Material fontMaterial = font != null ? font.material : null;
                    texture = fontMaterial != null ? fontMaterial.mainTexture : null;
                }
            }
            // A notification during Draw must survive this build.
            dirty = false;
            buffer.BeginDraw();
            buffer.PushMatrix(output.worldToLocalMatrix);
            try
            {
                foreach (BatchGraphic graphic in graphics)
                {
                    if (core.shouldAbortLayerBuild) break;
                    graphic.ClearDataDirty();
                    graphic.Draw(buffer);
                }
            }
            finally { buffer.PopMatrix(); }
            if (core.shouldAbortLayerBuild) return BuildResult.Interrupted;
            if (dirty)
            {
                quadCount = 0;
                return BuildResult.Retry;
            }
            if (buffer.exceedsLimit)
            {
                if (!m_CapacityLimitReported)
                    Debug.LogError($"BatchCanvas: a layer exceeds the {MaxQuads} quad limit; this layer was skipped.", output.owner);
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

        internal void Submit()
        {
            if (dirty || quadCount == 0)
            {
                output.Clear();
                if (!dirty) m_NeedsSubmit = false;
                return;
            }
            if (!m_NeedsSubmit) return;
            output.Submit(buffer.UpdateMesh(), sourceMaterial, texture);
            m_NeedsSubmit = false;
        }

        internal void Dispose(bool immediate)
        {
            output.Dispose(immediate);
            buffer.Dispose(immediate);
        }
    }
}
