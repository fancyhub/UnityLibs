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
        internal MyTargetInfo TargetInfo;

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

        protected virtual float MenuWidth => 240f;
        protected virtual bool DrawMenuSearchBar => true;

        protected OmiMenuTree MenuTree => _MenuTree;
        protected OmiMenuItem SelectedItem => _SelectedItem;

        protected abstract OmiMenuTree BuildMenuTree();

        protected virtual void OnEnable()
        {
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

            using (new EditorGUILayout.HorizontalScope())
            {
                _DrawSidebar();
                _DrawSelectedContent();
            }
        }

        private void _DrawSidebar()
        {
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox, GUILayout.Width(MenuWidth), GUILayout.ExpandHeight(true)))
            {
                if (DrawMenuSearchBar)
                {
                    _SearchText = EditorGUILayout.TextField(_SearchText, EditorStyles.toolbarSearchField);
                    EditorGUILayout.Space(4f);
                }

                _MenuScroll = EditorGUILayout.BeginScrollView(_MenuScroll);
                foreach (var child in _MenuTree.Root.Children)
                    _DrawMenuItem(child, 0);
                EditorGUILayout.EndScrollView();
            }
        }

        private void _DrawMenuItem(OmiMenuItem item, int depth)
        {
            bool hasSearch = !string.IsNullOrWhiteSpace(_SearchText);
            if (hasSearch && !_MatchesSearchRecursive(item, _SearchText.Trim()))
                return;

            bool hasChildren = item.Children.Count > 0;
            bool isSelected = item == _SelectedItem;

            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Space(depth * 14f);

                if (hasChildren)
                {
                    Rect foldoutRect = EditorGUILayout.GetControlRect(false, 22f, GUILayout.Width(14f));
                    item.Expanded = EditorGUI.Foldout(foldoutRect, item.Expanded, GUIContent.none, true);
                }
                else
                {
                    GUILayout.Space(14f);
                }

                GUIStyle style = isSelected ? EditorStyles.miniButtonMid : EditorStyles.label;
                Color prevBg = GUI.backgroundColor;
                if (isSelected)
                    GUI.backgroundColor = new Color(0.35f, 0.6f, 0.95f, 1f);

                if (GUILayout.Button(item.Name, style, GUILayout.Height(22f)))
                {
                    _SelectedItem = item;
                    if (hasChildren && item.TargetObject == null && item.OnDrawGUI == null)
                        item.Expanded = !item.Expanded;
                }

                GUI.backgroundColor = prevBg;
            }

            if (hasChildren && (item.Expanded || hasSearch))
            {
                foreach (var child in item.Children)
                    _DrawMenuItem(child, depth + 1);
            }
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
                            _SelectedItem.TargetInfo = new MyTargetInfo(_SelectedItem.TargetObject, _SelectedItem.SerializedObject);
                        }

                        EditorGUILayout.LabelField(_SelectedItem.Name, EditorStyles.largeLabel);
                        OmiEditorGUI.DrawHorizontalLine();
                        EditorGUILayout.Space(4f);

                        _SelectedItem.SerializedObject.Update();
                        OmiEditorGUI.DrawGroup(_SelectedItem.TargetInfo.Group, _SelectedItem.TargetInfo);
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
