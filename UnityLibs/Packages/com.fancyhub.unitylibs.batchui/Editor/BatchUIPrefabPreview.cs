/*************************************************************************************
 * Author  : cunyu.fan
 * Time    : 2026/12/18
 * Title   : 
 * Desc    : 
*************************************************************************************/


using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace FH.BatchUI.Editor
{
    [InitializeOnLoad]
    internal static class BatchUIPrefabPreview
    {
        static BatchUIPrefabPreview()
        {
            PrefabStage.prefabStageOpened += OnPrefabStageOpened;
            // A domain reload can occur while a prefab stage is already open.
            EditorApplication.delayCall += RestoreCurrentStage;
        }

        private static void RestoreCurrentStage()
        {
            var stage = PrefabStageUtility.GetCurrentPrefabStage();
            if (stage != null) TryAttachPreviewRoot(stage, false);
        }

        private static void OnPrefabStageOpened(PrefabStage stage)
        {
            TryAttachPreviewRoot(stage, true);
        }

        private static void TryAttachPreviewRoot(PrefabStage stage, bool newlyOpened)
        {
            try { AttachPreviewRoot(stage, newlyOpened); }
            catch (System.Exception exception) { Debug.LogException(exception); }
        }

        private static void AttachPreviewRoot(PrefabStage stage, bool newlyOpened)
        {
            if (stage.mode != PrefabStage.Mode.InIsolation) return;
            GameObject root = stage.prefabContentsRoot;
            if (root == null || !(root.transform is RectTransform) ||
                root.GetComponentInChildren<BatchCanvas>(true) != null ||
                root.GetComponentInChildren<BatchGraphic>(true) == null ||
                root.GetComponentInParent<BatchUIPreviewRootMarker>() != null)
                return;

            GameObject prefab = BatchUIPrefabPreviewSettings.instance.previewRootPrefab;
            if (prefab == null || AssetDatabase.GetAssetPath(prefab) == stage.assetPath) return;
            if (FindAttachmentPoint(prefab) == null)
            {
                Debug.LogWarning("Batch UI: the prefab preview root needs an enabled BatchCanvas under an enabled Canvas.", prefab);
                return;
            }

            bool wasSceneDirty = stage.scene.isDirty;
            var rect = (RectTransform)root.transform;
            Transform originalParent = rect.parent;
            Vector2 anchorMin = rect.anchorMin;
            Vector2 anchorMax = rect.anchorMax;
            Vector2 pivot = rect.pivot;
            Vector2 sizeDelta = rect.sizeDelta;
            Vector3 anchoredPosition = rect.anchoredPosition3D;
            Quaternion rotation = rect.localRotation;
            Vector3 scale = rect.localScale;
            GameObject previewRoot = null;
            bool attached = false;
            try
            {
                previewRoot = PrefabUtility.InstantiatePrefab(prefab, stage.scene) as GameObject;
                if (previewRoot == null) return;
                PrefabUtility.UnpackPrefabInstance(previewRoot, PrefabUnpackMode.OutermostRoot, InteractionMode.AutomatedAction);
                previewRoot.name = prefab.name + " (Batch UI Preview)";
                previewRoot.hideFlags = HideFlags.DontSave;
                var marker = previewRoot.AddComponent<BatchUIPreviewRootMarker>();
                if (marker == null)
                {
                    Debug.LogError("Batch UI: unable to mark the temporary prefab preview root.", previewRoot);
                    return;
                }
                marker.hideFlags = HideFlags.DontSave;

                BatchCanvas attachment = FindAttachmentPoint(previewRoot);
                if (attachment == null) return;

                rect.SetParent(attachment.transform, false);
                RestoreRect(rect, anchorMin, anchorMax, pivot, sizeDelta, anchoredPosition, rotation, scale);
                foreach (BatchGraphic graphic in root.GetComponentsInChildren<BatchGraphic>(true))
                    if (graphic.isActiveAndEnabled) graphic.RebindBatchCanvas();
                attached = true;
            }
            finally
            {
                if (!attached && previewRoot != null)
                {
                    if (rect != null && rect.IsChildOf(previewRoot.transform))
                    {
                        rect.SetParent(originalParent, false);
                        RestoreRect(rect, anchorMin, anchorMax, pivot, sizeDelta, anchoredPosition, rotation, scale);
                    }
                    Object.DestroyImmediate(previewRoot);
                }

                // Do not clear dirtiness on a restored stage: it may contain user edits.
                if (newlyOpened && !wasSceneDirty) stage.ClearDirtiness();
            }
        }

        private static void RestoreRect(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax,
            Vector2 pivot, Vector2 sizeDelta, Vector3 anchoredPosition, Quaternion rotation, Vector3 scale)
        {
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = pivot;
            rect.sizeDelta = sizeDelta;
            rect.anchoredPosition3D = anchoredPosition;
            rect.localRotation = rotation;
            rect.localScale = scale;
        }

        internal static BatchCanvas FindAttachmentPoint(GameObject root)
        {
            foreach (BatchCanvas batchCanvas in root.GetComponentsInChildren<BatchCanvas>(true))
            {
                if (!batchCanvas.enabled || !IsActiveInPrefab(batchCanvas.transform)) continue;
                Canvas canvas = batchCanvas.GetComponentInParent<Canvas>(true);
                if (canvas != null && canvas.enabled)
                    return batchCanvas;
            }
            return null;
        }

        private static bool IsActiveInPrefab(Transform transform)
        {
            for (Transform current = transform; current != null; current = current.parent)
                if (!current.gameObject.activeSelf) return false;
            return true;
        }
    }
}
