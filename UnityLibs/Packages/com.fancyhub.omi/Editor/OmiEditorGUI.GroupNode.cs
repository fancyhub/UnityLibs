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
        public static void DrawGroup(OmiGroupNode node, OmiTargetInfo targetInfo = null)
        {
            if (node == null)
                return;

            if (targetInfo != null && targetInfo.Target != null && node.ConditionAttributes != null)
            {
                foreach (var condAttr in node.ConditionAttributes)
                {
                    if (condAttr is ShowIfGroupAttribute showIfGroup)
                    {
                        if (!OmiMemberResolver.EvaluateCondition(targetInfo.Target, showIfGroup.Condition, showIfGroup.HasValue, showIfGroup.Value))
                            return;
                    }
                    else if (condAttr is HideIfGroupAttribute hideIfGroup)
                    {
                        if (OmiMemberResolver.EvaluateCondition(targetInfo.Target, hideIfGroup.Condition, hideIfGroup.HasValue, hideIfGroup.Value))
                            return;
                    }
                }
            }

            GroupAttribute attr = node.GroupAttr;
            if (attr == null)
            {
                _DrawLayoutItems(node.Items, targetInfo);
                return;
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
                            string stateKey = _GetGroupStateKey(node, targetInfo, "foldout");
                            bool expanded = SessionState.GetBool(stateKey, attr.DefaultExpanded);
                            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                            {
                                bool nextExpanded = EditorGUILayout.Foldout(expanded, node.Name, true, EditorStyles.foldoutHeader);
                                if (nextExpanded != expanded)
                                    SessionState.SetBool(stateKey, nextExpanded);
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

        private static void _DrawGroupInnerContent(OmiGroupNode node, OmiTargetInfo targetInfo)
        {
            if (node == null)
                return;

            GroupAttribute attr = node.GroupAttr;
            if (attr == null || !attr.TabChild)
            {
                _DrawLayoutItems(node.Items, targetInfo);
                return;
            }
            var tabs = node.Tabs;
            if (tabs == null || tabs.Length == 0)
            {
                _DrawLayoutItems(node.Items, targetInfo);
                return;
            }

            _DrawMemberList(node.DirectMembers);
            string stateKey = _GetGroupStateKey(node, targetInfo, "tab");
            int tabIndex = Mathf.Clamp(SessionState.GetInt(stateKey, 0), 0, tabs.Length - 1);
            int newIndex = GUILayout.Toolbar(tabIndex, tabs);
            if (newIndex != tabIndex)
                SessionState.SetInt(stateKey, newIndex);

            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                DrawGroup(node.Children[newIndex], targetInfo);
            }
        }

        private static void _DrawLayoutItems(List<OmiLayoutItem> items, OmiTargetInfo targetInfo)
        {
            if (items == null)
                return;

            for (int i = 0; i < items.Count; i++)
            {
                var item = items[i];
                if (item.IsGroup)
                    DrawGroup(item.Group, targetInfo);
                else
                    Draw(item.Member);
            }
        }

        private static string _GetGroupStateKey(OmiGroupNode node, OmiTargetInfo targetInfo, string suffix)
        {
            string typeName = targetInfo != null && targetInfo.Target != null
                ? targetInfo.Target.GetType().FullName
                : "Global";
            return $"FH.Omi.{typeName}.{node.FullPath}.{suffix}";
        }

        public struct GroupBoxHandler : IGUIHandler
        {
            private GroupAttribute _Attr;
            public GroupBoxHandler(OmiGroupNode node)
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
            public GroupDirHandler(OmiGroupNode node)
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
