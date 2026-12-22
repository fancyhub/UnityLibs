/*************************************************************************************
 * Author  : cunyu.fan
 * Title   : Omi Editor GUI GroupNode
 * Desc    : Renders GroupNode hierarchy (Box, Foldout, Tab, Title, Toggle, Dir)
*************************************************************************************/

using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace FH.Omi.Editor
{
    public static partial class OmiEditorGUI
    {
        public static void DrawGroup(GroupNode node, MyTargetInfo targetInfo = null)
        {
            if (node == null)
                return;

            GroupAttribute attr = node.GroupAttr;
            if (attr == null)
            {
                _DrawMemberList(node.Members);
                _DrawNodeList(node.Children, targetInfo);
                return;
            }

            if (targetInfo != null && targetInfo.Target != null)
            {
                if (attr is ShowIfGroupAttribute showIfGroup)
                {
                    if (!OmiMemberResolver.EvaluateCondition(targetInfo.Target, showIfGroup.Condition, showIfGroup.HasValue, showIfGroup.Value))
                        return;
                }
                else if (attr is HideIfGroupAttribute hideIfGroup)
                {
                    if (OmiMemberResolver.EvaluateCondition(targetInfo.Target, hideIfGroup.Condition, hideIfGroup.HasValue, hideIfGroup.Value))
                        return;
                }
            }

            float prevLabelWidth = EditorGUIUtility.labelWidth;
            if (attr.LabelWidth > 0f)
                EditorGUIUtility.labelWidth = attr.LabelWidth;

            try
            {
                switch (attr.Style)
                {
                    case EGroupStyle.Box:
                        {
                            using var boxHandler = new GroupBoxHandler(node);
                            using var dirHandler = new GroupDirHandler(node);
                            _DrawGroupInnerContent(node, targetInfo);
                        }
                        break;

                    case EGroupStyle.Folder:
                        {
                            string key = "foldout_expanded";
                            bool expanded = node.GetUserData<object>(key) is bool b ? b : attr.DefaultExpanded;
                            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                            {
                                bool nextExpanded = EditorGUILayout.Foldout(expanded, node.Name, true, EditorStyles.foldoutHeader);
                                if (nextExpanded != expanded)
                                    node.SetUserData<object>(key, nextExpanded);
                                if (nextExpanded)
                                {
                                    EditorGUI.indentLevel++;
                                    using var dirHandler = new GroupDirHandler(node);
                                    _DrawGroupInnerContent(node, targetInfo);
                                    EditorGUI.indentLevel--;
                                }
                            }
                        }
                        break;

                    case EGroupStyle.Title:
                        {
                            DrawTitleHeader(node.Name, attr.Subtitle, true, true);
                            using var dirHandler = new GroupDirHandler(node);
                            _DrawGroupInnerContent(node, targetInfo);
                        }
                        break;

                    case EGroupStyle.Toggle:
                        {
                            bool toggleValue = true;
                            if (targetInfo != null && !string.IsNullOrEmpty(attr.ToggleMemberName))
                            {
                                if (OmiMemberResolver.TryGetMemberValue(targetInfo.Target, attr.ToggleMemberName, out object val) && val is bool bv)
                                    toggleValue = bv;
                            }

                            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                            {
                                bool nextToggle = EditorGUILayout.ToggleLeft(node.Name, toggleValue, EditorStyles.boldLabel);
                                if (nextToggle != toggleValue && targetInfo != null && !string.IsNullOrEmpty(attr.ToggleMemberName))
                                {
                                    Undo.RecordObject(targetInfo.Target, $"Toggle {attr.ToggleMemberName}");
                                    OmiMemberResolver.TrySetMemberValue(targetInfo.Target, attr.ToggleMemberName, nextToggle);
                                    EditorUtility.SetDirty(targetInfo.Target);
                                    targetInfo.SerializedObject.Update();
                                    toggleValue = nextToggle;
                                }

                                using (new EditorGUI.DisabledScope(!toggleValue))
                                {
                                    using var dirHandler = new GroupDirHandler(node);
                                    _DrawGroupInnerContent(node, targetInfo);
                                }
                            }
                        }
                        break;

                    case EGroupStyle.None:
                        {
                            using var dirHandler = new GroupDirHandler(node);
                            _DrawGroupInnerContent(node, targetInfo);
                        }
                        break;
                }
            }
            finally
            {
                if (attr.LabelWidth > 0f)
                    EditorGUIUtility.labelWidth = prevLabelWidth;
            }
        }

        private static void _DrawGroupInnerContent(GroupNode node, MyTargetInfo targetInfo)
        {
            if (node == null)
                return;

            GroupAttribute attr = node.GroupAttr;
            if (attr == null || !attr.TabChild)
            {
                _DrawMemberList(node.Members);
                _DrawNodeList(node.Children, targetInfo);
                return;
            }
            var tabs = node.Tabs;
            if (tabs == null || tabs.Length == 0)
            {
                _DrawMemberList(node.Members);
                _DrawNodeList(node.Children, targetInfo);
                return;
            }

            _DrawMemberList(node.Members);
            int tabIndex = Mathf.Clamp(node.GetUserData<int>("tab_index"), 0, tabs.Length - 1);
            int newIndex = GUILayout.Toolbar(tabIndex, tabs);
            if (newIndex != tabIndex)
                node.SetUserData("tab_index", newIndex);

            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                DrawGroup(node.Children[newIndex], targetInfo);
            }
        }

        private static void _DrawNodeList(List<GroupNode> nodeList, MyTargetInfo targetInfo)
        {
            if (nodeList == null)
                return;

            foreach (var child in nodeList)
                DrawGroup(child, targetInfo);
        }

        public struct GroupBoxHandler : IGUIHandler
        {
            private GroupAttribute _Attr;
            public GroupBoxHandler(GroupNode node)
            {
                _Attr = null;
                if (node == null)
                    return;
                _Attr = node.GroupAttr;
                EditorGUILayout.BeginVertical(EditorStyles.helpBox);
                if (_Attr.ShowLabel && !string.IsNullOrEmpty(node.Name))
                {
                    EditorGUILayout.LabelField(node.Name, EditorStyles.boldLabel);
                    DrawHorizontalLine();
                }
            }

            public void Dispose()
            {
                if (_Attr == null)
                    return;
                _Attr = null;
                EditorGUILayout.EndVertical();
                EditorGUILayout.Space(2f);
            }
        }

        public struct GroupDirHandler : IGUIHandler
        {
            private GroupAttribute _Attr;
            public GroupDirHandler(GroupNode node)
            {
                _Attr = null;
                if (node == null)
                    return;
                _Attr = node.GroupAttr;

                switch (_Attr.Dir)
                {
                    case EGroupDir.Horizontal:
                        EditorGUILayout.BeginHorizontal();
                        break;
                    case EGroupDir.Vertical:
                        EditorGUILayout.BeginVertical();
                        break;
                }
            }

            public void Dispose()
            {
                if (_Attr == null)
                    return;
                var dir = _Attr.Dir;
                _Attr = null;

                switch (dir)
                {
                    case EGroupDir.Horizontal:
                        EditorGUILayout.EndHorizontal();
                        break;
                    case EGroupDir.Vertical:
                        EditorGUILayout.EndVertical();
                        break;
                }
            }
        }
    }

    public interface IGUIHandler : IDisposable
    {
    }
}
