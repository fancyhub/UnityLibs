/*************************************************************************************
 * Author  : cunyu.fan
 * Title   : Omi Editor GUI
 * Desc    : Core member drawing pipeline for fields, properties, and button methods
*************************************************************************************/

using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace FH.Omi.Editor
{
    public static partial class OmiEditorGUI
    {
        private static readonly Dictionary<string, bool> _DetailedInfoExpanded = new Dictionary<string, bool>();
        private static readonly Dictionary<string, object[]> _ButtonParamCache = new Dictionary<string, object[]>();
        private static readonly Dictionary<string, bool> _ButtonFoldoutCache = new Dictionary<string, bool>();
        private static string _ActiveSearchFilter;

        internal static void SetActiveSearchFilter(string filter)
        {
            _ActiveSearchFilter = string.IsNullOrWhiteSpace(filter) ? null : filter.Trim();
        }

        public static void Draw(OmiMemberInfo info)
        {
            if (info == null || info.Target == null || info.Target.Target == null)
                return;

            object target = info.Target.Target;
            MemberInfo member = info.MemberInfo;

            if (!string.IsNullOrEmpty(_ActiveSearchFilter))
            {
                var labelAttr = member.GetCustomAttribute<LabelTextAttribute>();
                string displayName = labelAttr != null ? labelAttr.Text : member.Name;
                if (member.Name.IndexOf(_ActiveSearchFilter, StringComparison.OrdinalIgnoreCase) < 0
                    && displayName.IndexOf(_ActiveSearchFilter, StringComparison.OrdinalIgnoreCase) < 0)
                {
                    return;
                }
            }

            if (!_ShouldShow(target, member))
                return;

            var spaceAttr = member.GetCustomAttribute<PropertySpaceAttribute>();
            if (spaceAttr != null && spaceAttr.SpaceBefore > 0f)
                EditorGUILayout.Space(spaceAttr.SpaceBefore);

            foreach (var titleAttr in member.GetCustomAttributes<TitleAttribute>())
                DrawTitleHeader(titleAttr.Title, titleAttr.Subtitle, titleAttr.Bold, titleAttr.HorizontalLine);

            foreach (var infoBox in member.GetCustomAttributes<InfoBoxAttribute>())
            {
                if (string.IsNullOrEmpty(infoBox.VisibleIf) || OmiMemberResolver.EvaluateCondition(target, infoBox.VisibleIf))
                    EditorGUILayout.HelpBox(infoBox.Message, OmiMemberResolver.ToUnityMessageType(infoBox.InfoMessageType));
            }

            foreach (var detailedBox in member.GetCustomAttributes<DetailedInfoBoxAttribute>())
            {
                if (string.IsNullOrEmpty(detailedBox.VisibleIf) || OmiMemberResolver.EvaluateCondition(target, detailedBox.VisibleIf))
                    _DrawDetailedInfoBox(info, detailedBox);
            }

            bool disabled = _ShouldDisable(target, member);
            var indentAttr = member.GetCustomAttribute<IndentAttribute>();
            var labelWidthAttr = member.GetCustomAttribute<LabelWidthAttribute>();
            var colorAttr = member.GetCustomAttribute<GUIColorAttribute>();

            int prevIndent = EditorGUI.indentLevel;
            float prevLabelWidth = EditorGUIUtility.labelWidth;
            Color prevColor = GUI.color;

            if (indentAttr != null)
                EditorGUI.indentLevel += indentAttr.IndentLevel;
            if (labelWidthAttr != null && labelWidthAttr.Width > 0f)
                EditorGUIUtility.labelWidth = labelWidthAttr.Width;
            if (colorAttr != null)
            {
                Color c = new Color(colorAttr.R, colorAttr.G, colorAttr.B, colorAttr.A);
                if (!string.IsNullOrEmpty(colorAttr.GetColor))
                {
                    if (colorAttr.GetColor.StartsWith("#"))
                    {
                        if (ColorUtility.TryParseHtmlString(colorAttr.GetColor, out Color htmlColor))
                            c = htmlColor;
                    }
                    else if (OmiMemberResolver.TryGetMemberValue(target, colorAttr.GetColor, out object rawColor) && rawColor is Color resolvedColor)
                    {
                        c = resolvedColor;
                    }
                }
                GUI.color = c;
            }

            try
            {
                using (new EditorGUI.DisabledScope(disabled))
                {
                    if (info is OmiFieldInfo fieldInfo)
                    {
                        _DrawFieldInfo(fieldInfo);
                    }
                    else if (info is OmiPropertyInfo propInfo)
                    {
                        _DrawPropertyInfo(propInfo);
                    }
                    else if (info is OmiMethodInfo methodInfo)
                    {
                        _DrawMethodInfo(methodInfo);
                    }
                }
            }
            finally
            {
                GUI.color = prevColor;
                EditorGUIUtility.labelWidth = prevLabelWidth;
                EditorGUI.indentLevel = prevIndent;
            }

            if (spaceAttr != null && spaceAttr.SpaceAfter > 0f)
                EditorGUILayout.Space(spaceAttr.SpaceAfter);
        }

        private static bool _ShouldShow(object target, MemberInfo member)
        {
            if (Application.isPlaying && member.IsDefined(typeof(HideInPlayModeAttribute), true))
                return false;
            if (!Application.isPlaying && member.IsDefined(typeof(HideInEditorModeAttribute), true))
                return false;

            foreach (var showIf in member.GetCustomAttributes<ShowIfAttribute>())
            {
                if (!OmiMemberResolver.EvaluateCondition(target, showIf.Condition, showIf.HasValue, showIf.Value))
                    return false;
            }

            foreach (var hideIf in member.GetCustomAttributes<HideIfAttribute>())
            {
                if (OmiMemberResolver.EvaluateCondition(target, hideIf.Condition, hideIf.HasValue, hideIf.Value))
                    return false;
            }

            return true;
        }

        private static bool _ShouldDisable(object target, MemberInfo member)
        {
            if (member.IsDefined(typeof(ReadOnlyAttribute), true))
                return true;
            if (Application.isPlaying && member.IsDefined(typeof(DisableInPlayModeAttribute), true))
                return true;
            if (!Application.isPlaying && member.IsDefined(typeof(DisableInEditorModeAttribute), true))
                return true;

            foreach (var enableIf in member.GetCustomAttributes<EnableIfAttribute>())
            {
                if (!OmiMemberResolver.EvaluateCondition(target, enableIf.Condition, enableIf.HasValue, enableIf.Value))
                    return true;
            }

            foreach (var disableIf in member.GetCustomAttributes<DisableIfAttribute>())
            {
                if (OmiMemberResolver.EvaluateCondition(target, disableIf.Condition, disableIf.HasValue, disableIf.Value))
                    return true;
            }

            return false;
        }

        private static void _DrawDetailedInfoBox(OmiMemberInfo info, DetailedInfoBoxAttribute attr)
        {
            string key = $"{info.Target.Target.GetInstanceID()}_{info.Name}_{attr.Message}";
            _DetailedInfoExpanded.TryGetValue(key, out bool expanded);
            string text = expanded ? $"{attr.Message}\n\n{attr.Details}" : attr.Message;
            EditorGUILayout.HelpBox(text, OmiMemberResolver.ToUnityMessageType(attr.InfoMessageType));
            Rect lastRect = GUILayoutUtility.GetLastRect();
            if (Event.current.type == EventType.MouseDown && lastRect.Contains(Event.current.mousePosition))
            {
                _DetailedInfoExpanded[key] = !expanded;
                Event.current.Use();
            }
        }

        private static void _DrawMemberList(List<OmiMemberInfo> memberList)
        {
            if (memberList == null)
                return;
            foreach (var p in memberList)
                Draw(p);
        }

        internal static void DrawTitleHeader(string title, string subtitle, bool bold, bool horizontalLine)
        {
            EditorGUILayout.Space(4f);
            GUIStyle style = bold ? EditorStyles.boldLabel : EditorStyles.label;
            if (!string.IsNullOrEmpty(title))
                EditorGUILayout.LabelField(title, style);
            if (!string.IsNullOrEmpty(subtitle))
                EditorGUILayout.LabelField(subtitle, EditorStyles.miniLabel);
            if (horizontalLine)
                DrawHorizontalLine();
        }

        internal static void DrawHorizontalLine(float height = 1f)
        {
            Rect rect = EditorGUILayout.GetControlRect(false, height + 2f);
            rect.height = height;
            rect.y += 1f;
            EditorGUI.DrawRect(rect, new Color(0.5f, 0.5f, 0.5f, 0.4f));
        }

        private static GUIContent _BuildLabel(MemberInfo member, string defaultName)
        {
            if (member.IsDefined(typeof(HideLabelAttribute), true))
                return GUIContent.none;

            var labelAttr = member.GetCustomAttribute<LabelTextAttribute>();
            string text = labelAttr != null ? labelAttr.Text : ObjectNames.NicifyVariableName(defaultName);
            var tooltipAttr = member.GetCustomAttribute<TooltipAttribute>();
            return tooltipAttr != null ? new GUIContent(text, tooltipAttr.tooltip) : new GUIContent(text);
        }

        private static void _DrawFieldInfo(OmiFieldInfo fieldInfo)
        {
            if (fieldInfo.SerializedProperty != null)
            {
                _DrawSerializedField(fieldInfo);
            }
            else
            {
                _DrawNonSerializedField(fieldInfo);
            }
        }

        private static void _DrawPropertyInfo(OmiPropertyInfo propInfo)
        {
            var prop = propInfo.PropertyInfo;
            if (!prop.CanRead)
                return;

            object target = propInfo.Target.Target;
            object value = prop.GetValue(target, null);
            GUIContent label = _BuildLabel(prop, prop.Name);

            _DrawValidationBoxes(target, prop, value);

            bool canWrite = prop.CanWrite && prop.GetSetMethod(true) != null;
            bool isCompositeClass = _IsCompositeObjectType(prop.PropertyType);
            using (new EditorGUI.DisabledScope(!canWrite && !isCompositeClass))
            {
                EditorGUI.BeginChangeCheck();
                string pathKey = $"{propInfo.Target.Target.GetInstanceID()}_{prop.Name}";
                object nextValue = _DrawObjectValue(label, value, prop.PropertyType, prop, target, pathKey, propInfo.Target.Target);
                if (EditorGUI.EndChangeCheck())
                {
                    if (canWrite)
                    {
                        nextValue = _ClampNumericValue(prop, nextValue);
                        Undo.RecordObject(propInfo.Target.Target, $"Edit {prop.Name}");
                        prop.SetValue(target, nextValue, null);
                        EditorUtility.SetDirty(propInfo.Target.Target);
                        _InvokeOnValueChanged(target, prop, nextValue);
                    }
                    else if (isCompositeClass)
                    {
                        EditorUtility.SetDirty(propInfo.Target.Target);
                        propInfo.Target.SerializedObject.Update();
                        _InvokeOnValueChanged(target, prop, value);
                    }
                }
            }
        }

        private static void _DrawMethodInfo(OmiMethodInfo methodInfo)
        {
            var method = methodInfo.MethodInfo;
            object target = methodInfo.Target.Target;

            if (method.IsDefined(typeof(OnInspectorGUIAttribute), true))
            {
                if (method.GetParameters().Length == 0)
                    method.Invoke(target, null);
                return;
            }

            var button = method.GetCustomAttribute<ButtonAttribute>();
            bool isButtonGroup = method.IsDefined(typeof(ButtonGroupAttribute), true);
            if (button == null && !isButtonGroup)
                return;

            string btnName = (button == null || string.IsNullOrEmpty(button.Text))
                ? ObjectNames.NicifyVariableName(method.Name)
                : button.Text;
            float btnHeight = button != null ? button.ButtonHeight : 0f;
            bool btnExpanded = button != null && button.Expanded;

            var parameters = method.GetParameters();
            if (parameters.Length == 0)
            {
                bool clicked = btnHeight > 0f
                    ? GUILayout.Button(btnName, GUILayout.Height(btnHeight))
                    : GUILayout.Button(btnName);

                if (clicked)
                {
                    foreach (var t in methodInfo.Target.SerializedObject.targetObjects)
                        method.Invoke(t, null);
                }
                return;
            }

            string cacheKey = $"{methodInfo.Target.Target.GetInstanceID()}_{method.DeclaringType?.FullName}_{method.Name}";
            if (!_ButtonParamCache.TryGetValue(cacheKey, out object[] args) || args.Length != parameters.Length)
            {
                args = new object[parameters.Length];
                for (int i = 0; i < parameters.Length; i++)
                {
                    args[i] = parameters[i].HasDefaultValue
                        ? parameters[i].DefaultValue
                        : _GetDefaultValue(parameters[i].ParameterType);
                }
                _ButtonParamCache[cacheKey] = args;
            }

            if (!_ButtonFoldoutCache.TryGetValue(cacheKey, out bool expanded))
                expanded = btnExpanded;

            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    expanded = EditorGUILayout.Foldout(expanded, btnName, true);
                    _ButtonFoldoutCache[cacheKey] = expanded;
                    bool clicked = btnHeight > 0f
                        ? GUILayout.Button("Invoke", GUILayout.Width(72f), GUILayout.Height(btnHeight))
                        : GUILayout.Button("Invoke", GUILayout.Width(72f));
                    if (clicked)
                    {
                        foreach (var t in methodInfo.Target.SerializedObject.targetObjects)
                            method.Invoke(t, args);
                    }
                }

                if (expanded)
                {
                    EditorGUI.indentLevel++;
                    for (int i = 0; i < parameters.Length; i++)
                    {
                        var p = parameters[i];
                        args[i] = _DrawRawValueField(new GUIContent(ObjectNames.NicifyVariableName(p.Name)), args[i], p.ParameterType);
                    }
                    EditorGUI.indentLevel--;
                }
            }
        }
    }
}
