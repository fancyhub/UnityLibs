/*************************************************************************************
 * Author  : cunyu.fan
 * Time    : 2026/12/17
 * Title   : 
 * Desc    : 
*************************************************************************************/

using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FH.BatchUI
{
    /// <summary>Common state and change notifications for a batched UI element.</summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RectTransform))]
    public abstract partial class BatchGraphic : UIBehaviour
    {
        /// <summary>Resources used by BatchCanvas to select a layer.</summary>
        public readonly struct LayerResources
        {
            public readonly BatchCanvas.LayerType type;
            public readonly int layerIndex;
            // The material explicitly assigned to the graphic; null inherits the layer's material.
            public readonly Material material;
            public readonly Sprite sprite;
            public readonly BatchTextFont font;

            public LayerResources(int layerIndex, Sprite sprite, Material material)
            {
                type = BatchCanvas.LayerType.Atlas;
                this.layerIndex = layerIndex;
                this.material = material;
                this.sprite = sprite;
                font = null;
            }

            public LayerResources(int layerIndex, BatchTextFont font, Material material)
            {
                type = BatchCanvas.LayerType.Font;
                this.layerIndex = layerIndex;
                this.material = material;
                sprite = null;
                this.font = font;
            }
        }
        [SerializeField, InspectorName("Color")] protected Color m_Color = Color.white;
        [SerializeField] private Material m_Material;
        [SerializeField, Tooltip("-1 selects the first matching layer; otherwise this is the BatchCanvas layer index.")]
        private int m_LayerIndex = -1;

        private bool m_DataDirty = true;
        private Sprite m_InvalidDrawSprite;
        private string m_SpriteDrawError;

        public Color color
        {
            get => m_Color;
            set { if (m_Color == value) return; m_Color = value; SetVerticesDirty(); }
        }

        protected virtual Material defaultMaterial => Graphic.defaultGraphicMaterial;
        protected Material assignedMaterial => m_Material;

        public Material material
        {
            get => m_Material != null ? m_Material : defaultMaterial;
            set { if (m_Material == value) return; m_Material = value; SetLayerDirty(); }
        }

        public int layerIndex
        {
            get => m_LayerIndex;
            set { if (m_LayerIndex == value) return; m_LayerIndex = value; SetLayerDirty(); }
        }

        protected internal abstract void Draw(BatchMeshRenderer renderer);
        protected internal virtual void PrepareForRender() { }

        protected internal virtual bool TryGetLayerResources(out LayerResources resources)
        {
            resources = default;
            return false;
        }

        protected bool CanDrawSprite(Sprite sprite)
        {
            string error = null;
            if (sprite != null)
            {
                if (sprite.texture == null) error = "Sprite texture is not available; ensure its atlas is loaded.";
                else if (sprite.associatedAlphaSplitTexture != null) error = "Sprites with a separate alpha texture are not supported.";
                else if (sprite.packed && (sprite.packingMode == SpritePackingMode.Tight || sprite.packingRotation != SpritePackingRotation.None))
                    error = "Only rectangular sprites without atlas rotation are supported.";
            }
            if (error == null)
            {
                m_InvalidDrawSprite = null;
                m_SpriteDrawError = null;
                return true;
            }
            if (m_InvalidDrawSprite != sprite || m_SpriteDrawError != error)
            {
                m_InvalidDrawSprite = sprite;
                m_SpriteDrawError = error;
                Debug.LogError("BatchGraphic: " + error + " The graphic was skipped.", this);
            }
            return false;
        }

        public virtual void SetVerticesDirty()
        {
            m_DataDirty = true;
        }

        internal void ClearDataDirty() { m_DataDirty = false; }

        /// <summary>Notifies the owner that resources may require another layer and the graphic needs rebuilding.</summary>
        public virtual void SetLayerDirty()
        {
            m_DataDirty = true;
            if (isActiveAndEnabled && m_BatchCanvas != null)
                m_BatchCanvas.NotifyChanged(this, BatchGraphicChange.PossibleLayerChange);
        }

        /// <summary>Compatibility alias for resource changes that may affect the layer.</summary>
        public virtual void SetMaterialDirty() { SetLayerDirty(); }
    }
}
