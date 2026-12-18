/*************************************************************************************
 * Author  : cunyu.fan
 * Time    : 2026/12/17
 * Title   : 
 * Desc    : 
*************************************************************************************/

using UnityEngine;

namespace FH.BatchUI
{
    /// <summary>Owns one non-serialized UGUI child and all CanvasRenderer calls for a layer.</summary>
    internal sealed class BatchLayerRenderer
    {
        private readonly CanvasRenderer renderer;
        private bool submitted;
        internal readonly BatchCanvas owner;
        internal Matrix4x4 worldToLocalMatrix => renderer.transform.worldToLocalMatrix;

        internal BatchLayerRenderer(BatchCanvas owner, int index)
        {
            this.owner = owner;
            var gameObject = new GameObject("Batch Layer " + index, typeof(RectTransform), typeof(CanvasRenderer));
            gameObject.hideFlags = HideFlags.HideInHierarchy | HideFlags.DontSave;
            RectTransform rect = (RectTransform)gameObject.transform;
            rect.SetParent(owner.transform, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = ((RectTransform)owner.transform).pivot;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            rect.localRotation = Quaternion.identity;
            rect.localScale = Vector3.one;
            renderer = gameObject.GetComponent<CanvasRenderer>();
        }

        internal void SetVisible(bool visible)
        {
            if (renderer != null) renderer.cull = !visible;
        }

        internal void SetAsLastSibling()
        {
            if (renderer != null) renderer.transform.SetAsLastSibling();
        }

        internal void UpdateRect(Vector2 pivot)
        {
            if (renderer == null) return;
            RectTransform rect = (RectTransform)renderer.transform;
            rect.pivot = pivot;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        internal void Clear()
        {
            if (submitted) renderer.Clear();
            submitted = false;
        }

        internal void Submit(Mesh mesh, Material material, Texture texture)
        {
            renderer.materialCount = 1;
            renderer.SetMaterial(material, 0);
            renderer.SetTexture(texture);
            renderer.SetMesh(mesh);
            submitted = true;
        }

        internal void Dispose(bool immediate)
        {
            if (renderer == null) return;
            renderer.gameObject.SetActive(false);
            if (immediate || !Application.isPlaying) Object.DestroyImmediate(renderer.gameObject);
            else Object.Destroy(renderer.gameObject);
        }
    }
}
