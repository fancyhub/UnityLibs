/*************************************************************************************
 * Author  : cunyu.fan
 * Title   : ScriptableObject Creator Window
 * Desc    : Searchable window to preview, configure, and create ScriptableObject assets
*************************************************************************************/

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace FH.Omi.Editor
{
    public sealed class ScriptableObjectCreatorWindow : EditorWindow
    {
        private sealed class TypeEntry
        {
            public Type Type;
            public string Name;
            public string Namespace;
            public string AssemblyName;
            public string DefaultFileName;
            public bool IsUnityOrEditor;
        }

        private readonly List<TypeEntry> _AllTypes = new List<TypeEntry>();
        private readonly List<TypeEntry> _FilteredTypes = new List<TypeEntry>();

        private string _SearchText = string.Empty;
        private bool _IncludeUnityAndEditorTypes = false;
        private int _SelectedIndex = -1;

        private TypeEntry _CurrentEntry;
        private ScriptableObject _PreviewInstance;
        private SerializedObject _PreviewSerializedObject;
        private OmiTargetInfo _PreviewTargetInfo;

        private string _TargetFolder = "Assets";
        private string _AssetName = string.Empty;

        private Vector2 _ListScroll;
        private Vector2 _PreviewScroll;

        //[CreateAssetMenu(fileName = "NoticeConfig", menuName = "fancyhub/NoticeConfig")]
        [MenuItem("Tools/FancyHub/Omi/ScriptableObject Creator")]
        [MenuItem("Assets/Create/fancyhub/Omi ScriptableObject Creator...", false, -1)]
        public static void Open()
        {
            var window = GetWindow<ScriptableObjectCreatorWindow>("SO Creator");
            window.minSize = new Vector2(760f, 480f);
            window._TargetFolder = _GetSelectedProjectFolder();
            window.Show();
        }

        private void OnEnable()
        {
            _TargetFolder = _GetSelectedProjectFolder();
            _RefreshTypes();
        }

        private void OnDisable()
        {
            _ClearPreview();
        }

        private void _RefreshTypes()
        {
            _AllTypes.Clear();
            var types = TypeCache.GetTypesDerivedFrom<ScriptableObject>();

            foreach (var type in types)
            {
                if (type == null || type.IsAbstract || type.IsGenericType || type.IsNestedPrivate)
                    continue;
                if (typeof(UnityEditor.Editor).IsAssignableFrom(type) || typeof(EditorWindow).IsAssignableFrom(type))
                    continue;
                if (type.Namespace != null && type.Namespace.StartsWith("FH.Omi.Editor.Demo", StringComparison.Ordinal))
                    continue;

                string asmName = type.Assembly.GetName().Name ?? string.Empty;
                bool isUnityOrEditor =
                    asmName.StartsWith("Unity", StringComparison.Ordinal) ||
                    asmName.EndsWith(".Editor", StringComparison.OrdinalIgnoreCase) ||
                    asmName.EndsWith("Editor", StringComparison.Ordinal) ||
                    (type.Namespace != null && (type.Namespace.StartsWith("Unity", StringComparison.Ordinal) || type.Namespace.Contains(".Editor")));

                var menuAttr = type.GetCustomAttribute<CreateAssetMenuAttribute>();
                string defaultFileName = menuAttr != null && !string.IsNullOrEmpty(menuAttr.fileName)
                    ? menuAttr.fileName
                    : type.Name;

                _AllTypes.Add(new TypeEntry
                {
                    Type = type,
                    Name = type.Name,
                    Namespace = string.IsNullOrEmpty(type.Namespace) ? "(Global)" : type.Namespace,
                    AssemblyName = asmName,
                    DefaultFileName = defaultFileName,
                    IsUnityOrEditor = isUnityOrEditor,
                });
            }

            _AllTypes.Sort((a, b) =>
            {
                int nsCmp = string.Compare(a.Namespace, b.Namespace, StringComparison.OrdinalIgnoreCase);
                return nsCmp != 0 ? nsCmp : string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase);
            });

            _ApplyFilter();
        }

        private void _ApplyFilter()
        {
            _FilteredTypes.Clear();
            string query = _SearchText?.Trim() ?? string.Empty;

            foreach (var entry in _AllTypes)
            {
                if (!_IncludeUnityAndEditorTypes && entry.IsUnityOrEditor)
                    continue;

                if (!string.IsNullOrEmpty(query)
                    && entry.Name.IndexOf(query, StringComparison.OrdinalIgnoreCase) < 0
                    && entry.Namespace.IndexOf(query, StringComparison.OrdinalIgnoreCase) < 0)
                {
                    continue;
                }

                _FilteredTypes.Add(entry);
            }

            if (_FilteredTypes.Count == 0)
            {
                _SelectedIndex = -1;
                _SelectEntry(null);
                return;
            }

            if (_CurrentEntry != null)
            {
                int existingIdx = _FilteredTypes.IndexOf(_CurrentEntry);
                if (existingIdx >= 0)
                {
                    _SelectedIndex = existingIdx;
                    return;
                }
            }

            _SelectedIndex = 0;
            _SelectEntry(_FilteredTypes[0]);
        }

        private void _SelectEntry(TypeEntry entry)
        {
            if (_CurrentEntry == entry && _PreviewInstance != null)
                return;

            _ClearPreview();
            _CurrentEntry = entry;
            if (entry == null)
                return;

            _AssetName = entry.DefaultFileName;
            _CreatePreviewInstance(entry.Type);
        }

        private void _CreatePreviewInstance(Type type)
        {
            _ClearPreview();
            try
            {
                _PreviewInstance = CreateInstance(type);
                if (_PreviewInstance != null)
                {
                    _PreviewInstance.hideFlags = HideFlags.HideAndDontSave;
                    _PreviewSerializedObject = new SerializedObject(_PreviewInstance);
                    _PreviewTargetInfo = new OmiTargetInfo(_PreviewInstance, _PreviewSerializedObject);
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[Omi SO Creator] Failed to create preview for {type.FullName}: {ex.Message}");
            }
        }

        private void _ClearPreview()
        {
            _PreviewTargetInfo = null;
            _PreviewSerializedObject = null;
            if (_PreviewInstance != null)
            {
                DestroyImmediate(_PreviewInstance);
                _PreviewInstance = null;
            }
        }

        private void OnGUI()
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                _DrawTypeListSidebar();
                _DrawCreatorPanel();
            }
        }

        private void _DrawTypeListSidebar()
        {
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox, GUILayout.Width(280f), GUILayout.ExpandHeight(true)))
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    EditorGUILayout.LabelField($"ScriptableObjects ({_FilteredTypes.Count})", EditorStyles.boldLabel);
                    if (GUILayout.Button("Refresh", EditorStyles.miniButton, GUILayout.Width(58f)))
                        _RefreshTypes();
                }

                EditorGUI.BeginChangeCheck();
                _SearchText = EditorGUILayout.TextField(_SearchText, EditorStyles.toolbarSearchField);
                _IncludeUnityAndEditorTypes = EditorGUILayout.ToggleLeft("Include Unity & Editor Types", _IncludeUnityAndEditorTypes);
                if (EditorGUI.EndChangeCheck())
                    _ApplyFilter();

                EditorGUILayout.Space(4f);

                _ListScroll = EditorGUILayout.BeginScrollView(_ListScroll);
                string lastNamespace = null;
                for (int i = 0; i < _FilteredTypes.Count; i++)
                {
                    var entry = _FilteredTypes[i];
                    if (entry.Namespace != lastNamespace)
                    {
                        if (lastNamespace != null)
                            EditorGUILayout.Space(6f);
                        EditorGUILayout.LabelField(entry.Namespace, EditorStyles.miniBoldLabel);
                        lastNamespace = entry.Namespace;
                    }

                    bool isSelected = i == _SelectedIndex;
                    GUIStyle style = isSelected ? EditorStyles.miniButtonMid : EditorStyles.label;
                    Color prevBg = GUI.backgroundColor;
                    if (isSelected)
                        GUI.backgroundColor = new Color(0.35f, 0.6f, 0.95f, 1f);

                    if (GUILayout.Button(entry.Name, style, GUILayout.Height(22f)))
                    {
                        _SelectedIndex = i;
                        _SelectEntry(entry);
                    }

                    GUI.backgroundColor = prevBg;
                }
                EditorGUILayout.EndScrollView();
            }
        }

        private void _DrawCreatorPanel()
        {
            using (new EditorGUILayout.VerticalScope(GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true)))
            {
                if (_CurrentEntry == null)
                {
                    EditorGUILayout.HelpBox("No matching ScriptableObject types found.", MessageType.Info);
                    return;
                }

                EditorGUILayout.Space(4f);
                EditorGUILayout.LabelField(_CurrentEntry.Name, EditorStyles.largeLabel);
                EditorGUILayout.LabelField($"{_CurrentEntry.Namespace}  [{_CurrentEntry.AssemblyName}]", EditorStyles.miniLabel);
                OmiEditorGUI.DrawHorizontalLine();

                using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                {
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        _TargetFolder = EditorGUILayout.TextField("Target Folder", _TargetFolder);
                        if (GUILayout.Button("Current", GUILayout.Width(60f)))
                            _TargetFolder = _GetSelectedProjectFolder();
                        if (GUILayout.Button("...", GUILayout.Width(28f)))
                        {
                            string chosen = EditorUtility.OpenFolderPanel("Select Target Folder", Application.dataPath, string.Empty);
                            if (!string.IsNullOrEmpty(chosen) && chosen.StartsWith(Application.dataPath, StringComparison.OrdinalIgnoreCase))
                                _TargetFolder = "Assets" + chosen.Substring(Application.dataPath.Length);
                        }
                    }

                    _AssetName = EditorGUILayout.TextField("Asset Name", _AssetName);

                    EditorGUILayout.Space(4f);
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        if (GUILayout.Button("Reset Preview", GUILayout.Height(26f), GUILayout.Width(110f)))
                            _CreatePreviewInstance(_CurrentEntry.Type);

                        Color prevBg = GUI.backgroundColor;
                        GUI.backgroundColor = new Color(0.35f, 0.78f, 0.45f, 1f);
                        if (GUILayout.Button("Create Asset", GUILayout.Height(26f)))
                            _CreateAsset();
                        GUI.backgroundColor = prevBg;
                    }
                }

                EditorGUILayout.Space(4f);

                _PreviewScroll = EditorGUILayout.BeginScrollView(_PreviewScroll);
                if (_PreviewInstance != null && _PreviewSerializedObject != null && _PreviewTargetInfo != null)
                {
                    using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                    {
                        EditorGUILayout.LabelField("Initial Values Preview", EditorStyles.boldLabel);
                        EditorGUILayout.Space(2f);
                        _PreviewSerializedObject.Update();
                        OmiEditorGUI.DrawGroup(_PreviewTargetInfo.RootGroup, _PreviewTargetInfo);
                        _PreviewSerializedObject.ApplyModifiedProperties();
                    }
                }
                EditorGUILayout.EndScrollView();
            }
        }

        private void _CreateAsset()
        {
            if (_CurrentEntry == null)
                return;

            string folder = string.IsNullOrWhiteSpace(_TargetFolder) ? "Assets" : _TargetFolder.Trim().Replace('\\', '/');
            if (!folder.StartsWith("Assets", StringComparison.Ordinal))
            {
                EditorUtility.DisplayDialog("Invalid Folder", "Target folder must be inside the Assets directory.", "OK");
                return;
            }

            if (!AssetDatabase.IsValidFolder(folder))
            {
                Directory.CreateDirectory(folder);
                AssetDatabase.Refresh();
            }

            string fileName = string.IsNullOrWhiteSpace(_AssetName) ? _CurrentEntry.DefaultFileName : _AssetName.Trim();
            if (!fileName.EndsWith(".asset", StringComparison.OrdinalIgnoreCase))
                fileName += ".asset";

            string assetPath = AssetDatabase.GenerateUniqueAssetPath($"{folder}/{fileName}");

            ScriptableObject asset = _PreviewInstance != null
                ? Instantiate(_PreviewInstance)
                : CreateInstance(_CurrentEntry.Type);
            asset.hideFlags = HideFlags.None;
            asset.name = Path.GetFileNameWithoutExtension(assetPath);

            AssetDatabase.CreateAsset(asset, assetPath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            EditorUtility.FocusProjectWindow();
            Selection.activeObject = asset;
            EditorGUIUtility.PingObject(asset);
        }

        private static string _GetSelectedProjectFolder()
        {
            var obj = Selection.activeObject;
            if (obj != null)
            {
                string path = AssetDatabase.GetAssetPath(obj);
                if (!string.IsNullOrEmpty(path))
                {
                    if (AssetDatabase.IsValidFolder(path))
                        return path;
                    string dir = Path.GetDirectoryName(path);
                    if (!string.IsNullOrEmpty(dir))
                        return dir.Replace('\\', '/');
                }
            }
            return "Assets";
        }
    }
}
