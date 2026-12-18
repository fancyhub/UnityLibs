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
    /// <summary>Owns the runtime layers and coordinates their rendering resources.</summary>
    internal sealed class BatchLayerManager
    {
        private readonly List<BatchLayer> m_Layers = new List<BatchLayer>();

        internal bool isCreated { get; private set; }
        internal int count => m_Layers.Count;
        internal BatchLayer this[int index] => m_Layers[index];

        internal void Create(BatchCanvas owner, IReadOnlyList<BatchCanvas.LayerDefinition> definitions)
        {
            for (int i = 0; i < definitions.Count; ++i)
                m_Layers.Add(new BatchLayer(new BatchCanvas.LayerSettings(definitions[i]), new BatchLayerRenderer(owner, i)));
            isCreated = true;
        }

        internal void Destroy(bool immediate = false)
        {
            foreach (BatchLayer layer in m_Layers) layer.Dispose(immediate);
            m_Layers.Clear();
            isCreated = false;
        }

        internal bool IsValidIndex(int index) => index >= 0 && index < m_Layers.Count;

        internal int FindLayer(in BatchGraphic.LayerResources resources)
        {
            int selected = resources.layerIndex;
            if (selected < -1 || selected >= m_Layers.Count) return -1;
            if (selected >= 0) return m_Layers[selected].IsMatch(in resources) ? selected : -1;
            for (int i = 0; i < m_Layers.Count; ++i)
                if (m_Layers[i].IsMatch(in resources)) return i;
            return -1;
        }

        internal void MarkDirty(int index)
        {
            if (IsValidIndex(index)) m_Layers[index].MarkDirty();
        }

        internal void MarkOrderDirty(int index)
        {
            if (IsValidIndex(index)) m_Layers[index].MarkOrderDirty();
        }

        internal void MarkAllOrderDirty()
        {
            foreach (BatchLayer layer in m_Layers) layer.MarkOrderDirty();
        }

        internal void MarkAllDirty()
        {
            foreach (BatchLayer layer in m_Layers) layer.MarkDirty();
        }

        internal void SetVisible(bool visible)
        {
            foreach (BatchLayer layer in m_Layers) layer.output.SetVisible(visible);
        }

        internal void UpdateRect(Vector2 pivot)
        {
            foreach (BatchLayer layer in m_Layers)
            {
                layer.output.UpdateRect(pivot);
                layer.MarkDirty();
            }
        }

        internal void SetAsLastSibling()
        {
            foreach (BatchLayer layer in m_Layers) layer.output.SetAsLastSibling();
        }

        internal void BeginReorder()
        {
            foreach (BatchLayer layer in m_Layers) layer.BeginReorder();
        }

        internal void AddReorderedGraphic(int index, BatchGraphic graphic)
        {
            if (IsValidIndex(index)) m_Layers[index].AddReorderedGraphic(graphic);
        }

        internal void FinishReorder()
        {
            foreach (BatchLayer layer in m_Layers) layer.FinishReorder();
        }

        internal bool Build(BatchCanvasCore core)
        {
            bool needsRetry = false;
            foreach (BatchLayer layer in m_Layers)
            {
                BatchLayer.BuildResult result = layer.Build(core);
                if (result == BatchLayer.BuildResult.Interrupted)
                {
                    MarkAllDirty();
                    return true;
                }
                if (result == BatchLayer.BuildResult.Retry) needsRetry = true;
            }
            return needsRetry;
        }

        internal void Submit()
        {
            foreach (BatchLayer layer in m_Layers) layer.Submit();
        }
    }
}
