/*************************************************************************************
 * Author  : cunyu.fan
 * Title   : Omi Menu Editor Window
 * Desc    : Odin-style sidebar menu tree EditorWindow for multi-page tool windows
*************************************************************************************/

using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace FH.Omi.Editor
{
    public sealed class OmiMenuItem
    {
        public readonly string Name;
        public readonly string FullPath;
        public readonly List<OmiMenuItem> Children = new List<OmiMenuItem>();
        public UnityEngine.Object TargetObject;
        public Action OnDrawGUI;
        public bool Expanded = true;

        internal SerializedObject SerializedObject;
        internal OmiTargetInfo TargetInfo;

        public OmiMenuItem(string name, string fullPath)
        {
            Name = name;
            FullPath = fullPath;
        }
    }

    public sealed class OmiMenuTree
    {
        public readonly OmiMenuItem Root = new OmiMenuItem(string.Empty, string.Empty);
        public readonly List<OmiMenuItem> AllItems = new List<OmiMenuItem>();

        public OmiMenuItem Add(string path, UnityEngine.Object targetObject)
        {
            var item = _GetOrCreatePath(path);
            item.TargetObject = targetObject;
            item.OnDrawGUI = null;
            item.SerializedObject = null;
            item.TargetInfo = null;
            return item;
        }

        public OmiMenuItem Add(string path, Action onDrawGUI)
        {
            var item = _GetOrCreatePath(path);
            item.TargetObject = null;
            item.OnDrawGUI = onDrawGUI;
            item.SerializedObject = null;
            item.TargetInfo = null;
            return item;
        }

        public void AddAllAssetsAtPath(string menuPath, string assetFolderPath, Type assetType, bool includeSubDirectories = true)
        {
            if (string.IsNullOrEmpty(assetFolderPath) || assetType == null)
                return;

            string filter = $"t:{assetType.Name}";
            string[] guids = AssetDatabase.FindAssets(filter, new[] { assetFolderPath });
            foreach (var guid in guids)
            {
                string assetPath = AssetDatabase.GUIDToAssetPath(guid);
                if (!includeSubDirectories)
                {
                    string dir = System.IO.Path.GetDirectoryName(assetPath)?.Replace('\\', '/');
                    if (!string.Equals(dir, assetFolderPath.TrimEnd('/'), StringComparison.OrdinalIgnoreCase))
                        continue;
                }

                var asset = AssetDatabase.LoadAssetAtPath(assetPath, assetType);
                if (asset == null)
                    continue;

                string itemPath = string.IsNullOrEmpty(menuPath) ? asset.name : $"{menuPath.TrimEnd('/')}/{asset.name}";
                Add(itemPath, asset);
            }
        }

        private OmiMenuItem _GetOrCreatePath(string path)
        {
            if (string.IsNullOrEmpty(path))
                return Root;

            string[] parts = path.Split(new[] { '/' }, StringSplitOptions.RemoveEmptyEntries);
            OmiMenuItem current = Root;
            string acc = string.Empty;

            foreach (var part in parts)
            {
                acc = string.IsNullOrEmpty(acc) ? part : $"{acc}/{part}";
                OmiMenuItem child = current.Children.Find(x => x.Name == part);
                if (child == null)
                {
                    child = new OmiMenuItem(part, acc);
                    current.Children.Add(child);
                    AllItems.Add(child);
                }
                current = child;
            }

            return current;
        }
    }

    public abstract class OmiMenuEditorWindow : EditorWindow
    {
        private OmiMenuTree _MenuTree;
        private OmiMenuItem _SelectedItem;
        private string _SearchText = string.Empty;
        private Vector2 _MenuScroll;
        private Vector2 _ContentScroll;
        private GUIStyle _RowLabelStyle;
        private GUIStyle _ArrowStyle;

        protected virtual float MenuWidth => 240f;
        protected virtual bool DrawMenuSearchBar => true;

        protected OmiMenuTree MenuTree => _MenuTree;
        protected OmiMenuItem SelectedItem => _SelectedItem;

        protected abstract OmiMenuTree BuildMenuTree();

        protected virtual void OnEnable()
        {
            wantsMouseMove = true;
            ForceMenuTreeRebuild();
        }

        public void ForceMenuTreeRebuild()
        {
            string prevPath = _SelectedItem?.FullPath;
            _MenuTree = BuildMenuTree() ?? new OmiMenuTree();
            _SelectedItem = null;

            if (!string.IsNullOrEmpty(prevPath))
                _SelectedItem = _MenuTree.AllItems.Find(x => x.FullPath == prevPath);

            if (_SelectedItem == null)
                _SelectedItem = _MenuTree.AllItems.Find(x => x.TargetObject != null || x.OnDrawGUI != null) ?? (_MenuTree.AllItems.Count > 0 ? _MenuTree.AllItems[0] : null);
        }

        protected virtual void OnGUI()
        {
            if (_MenuTree == null)
                ForceMenuTreeRebuild();

            _EnsureStyles();

            using (new EditorGUILayout.HorizontalScope())
            {
                _DrawSidebar();
                _DrawVerticalSplitter();
                _DrawSelectedContent();
            }
        }

        private void _EnsureStyles()
        {
            if (_RowLabelStyle == null)
            {
                _RowLabelStyle = new GUIStyle(EditorStyles.label)
                {
                    alignment = TextAnchor.MiddleLeft,
                    fontSize = 12,
                    padding = new RectOffset(0, 0, 0, 0),
                    margin = new RectOffset(0, 0, 0, 0),
                };
            }

            if (_ArrowStyle == null)
            {
                _ArrowStyle = new GUIStyle(EditorStyles.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontSize = 9,
                    padding = new RectOffset(0, 0, 0, 0),
                    margin = new RectOffset(0, 0, 0, 0),
                };
            }
        }

        private static void _DrawVerticalSplitter()
        {
            Rect rect = GUILayoutUtility.GetRect(1f, 1f, GUILayout.Width(1f), GUILayout.ExpandHeight(true));
            Color lineColor = EditorGUIUtility.isProSkin ? new Color(0.12f, 0.12f, 0.12f, 1f) : new Color(0.6f, 0.6f, 0.6f, 1f);
            EditorGUI.DrawRect(rect, lineColor);
        }

        private void _DrawSidebar()
        {
            Rect sidebarRect = EditorGUILayout.BeginVertical(GUILayout.Width(MenuWidth), GUILayout.ExpandHeight(true));
            Color sidebarBg = EditorGUIUtility.isProSkin ? new Color(0.22f, 0.22f, 0.22f, 1f) : new Color(0.82f, 0.82f, 0.82f, 1f);
            if (Event.current.type == EventType.Repaint)
                EditorGUI.DrawRect(sidebarRect, sidebarBg);

            if (DrawMenuSearchBar)
            {
                using (new EditorGUILayout.HorizontalScope(new GUIStyle { padding = new RectOffset(6, 6, 6, 6) }))
                {
                    _SearchText = EditorGUILayout.TextField(_SearchText, EditorStyles.toolbarSearchField);
                    if (!string.IsNullOrEmpty(_SearchText))
                    {
                        if (GUILayout.Button("x", EditorStyles.miniButton, GUILayout.Width(18f), GUILayout.Height(16f)))
                        {
                            _SearchText = string.Empty;
                            GUI.FocusControl(null);
                        }
                    }
                }
                _DrawRowDivider(EditorGUILayout.GetControlRect(false, 1f));
            }

            _MenuScroll = EditorGUILayout.BeginScrollView(_MenuScroll, GUIStyle.none, GUI.skin.verticalScrollbar);
            foreach (var child in _MenuTree.Root.Children)
                _DrawMenuItem(child, 0);
            EditorGUILayout.EndScrollView();

            EditorGUILayout.EndVertical();
        }

        private void _DrawMenuItem(OmiMenuItem item, int depth)
        {
            bool hasSearch = !string.IsNullOrWhiteSpace(_SearchText);
            if (hasSearch && !_MatchesSearchRecursive(item, _SearchText.Trim()))
                return;

            bool hasChildren = item.Children.Count > 0;
            bool isSelected = item == _SelectedItem;

            const float rowHeight = 25f;
            Rect rowRect = GUILayoutUtility.GetRect(0f, rowHeight, GUILayout.ExpandWidth(true));
            bool isHover = rowRect.Contains(Event.current.mousePosition);

            if (Event.current.type == EventType.Repaint)
            {
                Color bgColor = Color.clear;
                if (isSelected)
                {
                    bgColor = EditorGUIUtility.isProSkin ? new Color(0.30f, 0.30f, 0.30f, 1f) : new Color(0.70f, 0.78f, 0.88f, 1f);
                }
                else if (isHover)
                {
                    bgColor = EditorGUIUtility.isProSkin ? new Color(0.26f, 0.26f, 0.26f, 1f) : new Color(0.78f, 0.78f, 0.78f, 1f);
                }
                else if (hasChildren && item.Expanded && depth == 0)
                {
                    bgColor = EditorGUIUtility.isProSkin ? new Color(0.25f, 0.25f, 0.25f, 1f) : new Color(0.79f, 0.79f, 0.79f, 1f);
                }

                if (bgColor.a > 0f)
                    EditorGUI.DrawRect(rowRect, bgColor);

                _DrawRowDivider(new Rect(rowRect.x, rowRect.yMax - 1f, rowRect.width, 1f));
            }

            float indent = 12f + depth * 16f;
            float arrowWidth = hasChildren ? 22f : 8f;
            Rect labelRect = new Rect(rowRect.x + indent, rowRect.y, rowRect.width - indent - arrowWidth, rowRect.height);
            GUI.Label(labelRect, item.Name, _RowLabelStyle);

            if (hasChildren)
            {
                Rect arrowRect = new Rect(rowRect.xMax - arrowWidth, rowRect.y, arrowWidth, rowRect.height);
                GUI.Label(arrowRect, item.Expanded ? "\u25BC" : "\u25B6", _ArrowStyle);
            }

            if (Event.current.type == EventType.MouseDown && Event.current.button == 0 && isHover)
            {
                if (hasChildren)
                {
                    if (item.TargetObject == null && item.OnDrawGUI == null)
                        item.Expanded = !item.Expanded;
                    else
                    {
                        _SelectedItem = item;
                        item.Expanded = !item.Expanded;
                    }
                }
                else
                {
                    _SelectedItem = item;
                }

                GUI.FocusControl(null);
                Event.current.Use();
                Repaint();
            }
            else if (Event.current.type == EventType.MouseMove && isHover)
            {
                Repaint();
            }

            if (hasChildren && (item.Expanded || hasSearch))
            {
                foreach (var child in item.Children)
                    _DrawMenuItem(child, depth + 1);
            }
        }

        private static void _DrawRowDivider(Rect rect)
        {
            Color dividerColor = EditorGUIUtility.isProSkin ? new Color(0.16f, 0.16f, 0.16f, 1f) : new Color(0.70f, 0.70f, 0.70f, 1f);
            EditorGUI.DrawRect(rect, dividerColor);
        }

        private static bool _MatchesSearchRecursive(OmiMenuItem item, string query)
        {
            if (item.Name.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0)
                return true;
            foreach (var child in item.Children)
            {
                if (_MatchesSearchRecursive(child, query))
                    return true;
            }
            return false;
        }

        private void _DrawSelectedContent()
        {
            using (new EditorGUILayout.VerticalScope(GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true)))
            {
                _ContentScroll = EditorGUILayout.BeginScrollView(_ContentScroll);
                using (new EditorGUILayout.VerticalScope(new GUIStyle { padding = new RectOffset(8, 8, 8, 8) }))
                {
                    OnBeginDrawEditors();

                    if (_SelectedItem == null)
                    {
                        EditorGUILayout.HelpBox("Select an item from the menu.", MessageType.Info);
                    }
                    else if (_SelectedItem.OnDrawGUI != null)
                    {
                        _SelectedItem.OnDrawGUI();
                    }
                    else if (_SelectedItem.TargetObject != null)
                    {
                        if (_SelectedItem.SerializedObject == null || _SelectedItem.TargetInfo == null)
                        {
                            _SelectedItem.SerializedObject = new SerializedObject(_SelectedItem.TargetObject);
                            _SelectedItem.TargetInfo = new OmiTargetInfo(_SelectedItem.TargetObject, _SelectedItem.SerializedObject);
                        }

                        EditorGUILayout.LabelField(_SelectedItem.Name, EditorStyles.largeLabel);
                        OmiEditorGUI.DrawHorizontalLine();
                        EditorGUILayout.Space(4f);

                        _SelectedItem.SerializedObject.Update();
                        OmiEditorGUI.DrawGroup(_SelectedItem.TargetInfo.RootGroup, _SelectedItem.TargetInfo);
                        _SelectedItem.SerializedObject.ApplyModifiedProperties();
                    }
                    else
                    {
                        EditorGUILayout.LabelField(_SelectedItem.Name, EditorStyles.largeLabel);
                    }

                    OnEndDrawEditors();
                }
                EditorGUILayout.EndScrollView();
            }
        }

        protected virtual void OnBeginDrawEditors() { }
        protected virtual void OnEndDrawEditors() { }
    }
}
