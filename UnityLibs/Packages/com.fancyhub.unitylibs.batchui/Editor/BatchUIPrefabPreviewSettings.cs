/*************************************************************************************
 * Author  : cunyu.fan
 * Time    : 2026/12/18
 * Title   : 
 * Desc    : 
*************************************************************************************/

using UnityEditor;
using UnityEngine;

namespace FH.BatchUI.Editor
{
    [FilePath("ProjectSettings/BatchUIPrefabPreviewSettings.asset", FilePathAttribute.Location.ProjectFolder)]
    internal sealed class BatchUIPrefabPreviewSettings : ScriptableSingleton<BatchUIPrefabPreviewSettings>
    {
        [SerializeField] private GameObject m_PreviewRootPrefab;

        internal GameObject previewRootPrefab => m_PreviewRootPrefab;

        [SettingsProvider]
        private static SettingsProvider CreateSettingsProvider()
        {
            return new SettingsProvider("Project/FancyHub/Batch UI", SettingsScope.Project)
            {
                label = "Batch UI",
                guiHandler = _ => DrawSettings(),
                keywords = new[] { "Batch UI", "Prefab", "Preview" }
            };
        }

        private static void DrawSettings()
        {
            var settings = instance;
            EditorGUI.BeginChangeCheck();
            var prefab = (GameObject)EditorGUILayout.ObjectField(
                new GUIContent("Prefab Preview Root", "Temporary parent for Batch UI prefabs opened in isolation."),
                settings.m_PreviewRootPrefab, typeof(GameObject), false);
            if (EditorGUI.EndChangeCheck())
            {
                if (prefab == null || (PrefabUtility.IsPartOfPrefabAsset(prefab) && prefab.transform.parent == null))
                {
                    settings.m_PreviewRootPrefab = prefab;
                    settings.Save(true);
                }
                else
                {
                    Debug.LogWarning("Batch UI: the preview root must be a prefab asset root.");
                }
            }

            if (settings.m_PreviewRootPrefab != null &&
                BatchUIPrefabPreview.FindAttachmentPoint(settings.m_PreviewRootPrefab) == null)
            {
                EditorGUILayout.HelpBox("The preview root needs an enabled BatchCanvas under an enabled Canvas.", MessageType.Warning);
            }
            EditorGUILayout.HelpBox("Reopen the prefab after changing the preview root.", MessageType.Info);
        }
    }
}
