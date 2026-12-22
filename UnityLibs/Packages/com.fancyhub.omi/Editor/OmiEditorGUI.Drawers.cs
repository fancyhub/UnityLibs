/*************************************************************************************
 * Author  : cunyu.fan
 * Title   : Omi Editor GUI Drawers
 * Desc    : Specialized field drawers, validation, clamping, and non-serialized editing
*************************************************************************************/

using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace FH.Omi.Editor
{
    public static partial class OmiEditorGUI
    {
        private static readonly Dictionary<string, bool> _InlineEditorExpanded = new Dictionary<string, bool>();
        private static readonly Dictionary<int, UnityEditor.Editor> _InlineEditorCache = new Dictionary<int, UnityEditor.Editor>();
        private static readonly Dictionary<string, bool> _ObjectFoldoutCache = new Dictionary<string, bool>();

        private static void _DrawSerializedField(OmiFieldInfo fieldInfo)
        {
            var prop = fieldInfo.SerializedProperty;
            var field = fieldInfo.FieldInfo;
            object target = fieldInfo.Target.Target;
            GUIContent label = _BuildLabel(field, field.Name);

            object currentVal = _TryGetFieldValue(field, target);
            _DrawValidationBoxes(target, field, currentVal);

            var suffixAttr = field.GetCustomAttribute<SuffixLabelAttribute>();
            var inlineButtons = new List<InlineButtonAttribute>(field.GetCustomAttributes<InlineButtonAttribute>());
            bool needHorizontal = (suffixAttr != null && !suffixAttr.Overlay) || inlineButtons.Count > 0;
            if (needHorizontal)
                EditorGUILayout.BeginHorizontal();

            EditorGUI.BeginChangeCheck();

            if (!_TryDrawSpecialSerializedField(prop, field, label, target))
            {
                EditorGUILayout.PropertyField(prop, label, true);
            }

            bool changed = EditorGUI.EndChangeCheck();

            if (suffixAttr != null)
            {
                if (!suffixAttr.Overlay)
                {
                    EditorGUILayout.LabelField(suffixAttr.Label, EditorStyles.miniLabel, GUILayout.Width(GUI.skin.label.CalcSize(new GUIContent(suffixAttr.Label)).x + 6f));
                }
                else
                {
                    Rect lastRect = GUILayoutUtility.GetLastRect();
                    var style = new GUIStyle(EditorStyles.miniLabel) { alignment = TextAnchor.MiddleRight };
                    Color c = GUI.color;
                    GUI.color = new Color(c.r, c.g, c.b, 0.65f);
                    GUI.Label(new Rect(lastRect.x, lastRect.y, lastRect.width - 4f, lastRect.height), suffixAttr.Label, style);
                    GUI.color = c;
                }
            }

            foreach (var ib in inlineButtons)
            {
                string btnLabel = string.IsNullOrEmpty(ib.Label) ? ObjectNames.NicifyVariableName(ib.Action) : ib.Label;
                float w = Mathf.Max(40f, GUI.skin.button.CalcSize(new GUIContent(btnLabel)).x + 8f);
                if (GUILayout.Button(btnLabel, EditorStyles.miniButton, GUILayout.Width(w)))
                {
                    OmiMemberResolver.InvokeAction(target, ib.Action);
                    fieldInfo.Target.SerializedObject.Update();
                }
            }

            if (needHorizontal)
                EditorGUILayout.EndHorizontal();

            if (changed)
            {
                _ClampSerializedProperty(field, prop);
                _WrapSerializedProperty(field, prop);
                fieldInfo.Target.SerializedObject.ApplyModifiedProperties();
                object newVal = _TryGetFieldValue(field, target);
                _InvokeOnValueChanged(target, field, newVal);
            }

            var inlineAttr = field.GetCustomAttribute<InlineEditorAttribute>();
            if (inlineAttr != null && prop.propertyType == SerializedPropertyType.ObjectReference && prop.objectReferenceValue != null)
            {
                _DrawInlineEditor(fieldInfo, prop.objectReferenceValue, inlineAttr.Expanded);
            }
        }

        private static bool _TryDrawSpecialSerializedField(SerializedProperty prop, FieldInfo field, GUIContent label, object target)
        {
            var drawerCtx = new OmiDrawerContext(prop.serializedObject.targetObject, target, field, prop, field.FieldType);
            if (OmiDrawerRegistry.TryDrawAttributes(field, label, drawerCtx))
                return true;

            object currentVal = _TryGetFieldValue(field, target);
            if (OmiDrawerRegistry.TryDrawValue(field.FieldType, label, currentVal, drawerCtx, out object nextVal))
            {
                if (!Equals(nextVal, currentVal))
                {
                    Undo.RecordObject(prop.serializedObject.targetObject, $"Edit {field.Name}");
                    field.SetValue(target, nextVal);
                    EditorUtility.SetDirty(prop.serializedObject.targetObject);
                    prop.serializedObject.Update();
                }
                return true;
            }

            if (_TryDrawAdvancedSerializedField(prop, field, label, target))
                return true;

            var dropdown = field.GetCustomAttribute<ValueDropdownAttribute>();
            if (dropdown != null)
            {
                _DrawValueDropdownSerialized(prop, field, label, target, dropdown);
                return true;
            }

            var progressBar = field.GetCustomAttribute<ProgressBarAttribute>();
            if (progressBar != null && (prop.propertyType == SerializedPropertyType.Float || prop.propertyType == SerializedPropertyType.Integer))
            {
                double min = progressBar.Min;
                double max = progressBar.Max;
                if (!string.IsNullOrEmpty(progressBar.MinGetter))
                    OmiMemberResolver.TryGetDouble(target, progressBar.MinGetter, min, out min);
                if (!string.IsNullOrEmpty(progressBar.MaxGetter))
                    OmiMemberResolver.TryGetDouble(target, progressBar.MaxGetter, max, out max);

                double val = prop.propertyType == SerializedPropertyType.Float ? prop.floatValue : prop.intValue;
                double next = _DrawProgressBar(label, val, min, max, progressBar);
                if (Math.Abs(next - val) > 1e-6)
                {
                    if (prop.propertyType == SerializedPropertyType.Float)
                        prop.floatValue = (float)next;
                    else
                        prop.intValue = Mathf.RoundToInt((float)next);
                }
                return true;
            }

            var minMax = field.GetCustomAttribute<MinMaxSliderAttribute>();
            if (minMax != null && (prop.propertyType == SerializedPropertyType.Vector2 || prop.propertyType == SerializedPropertyType.Vector2Int))
            {
                Vector2 v = prop.propertyType == SerializedPropertyType.Vector2
                    ? prop.vector2Value
                    : new Vector2(prop.vector2IntValue.x, prop.vector2IntValue.y);
                Vector2 next = _DrawMinMaxSlider(label, v, minMax.MinValue, minMax.MaxValue, minMax.ShowFields, prop.propertyType == SerializedPropertyType.Vector2Int);
                if (prop.propertyType == SerializedPropertyType.Vector2)
                    prop.vector2Value = next;
                else
                    prop.vector2IntValue = new Vector2Int(Mathf.RoundToInt(next.x), Mathf.RoundToInt(next.y));
                return true;
            }

            if (field.IsDefined(typeof(EnumToggleButtonsAttribute), true) && prop.propertyType == SerializedPropertyType.Enum)
            {
                int next = _DrawEnumToggleButtons(label, prop.enumValueIndex, prop.enumDisplayNames);
                if (next != prop.enumValueIndex)
                    prop.enumValueIndex = next;
                return true;
            }

            var preview = field.GetCustomAttribute<PreviewFieldAttribute>();
            if (preview != null && prop.propertyType == SerializedPropertyType.ObjectReference)
            {
                prop.objectReferenceValue = _DrawPreviewField(label, prop.objectReferenceValue, field.FieldType, preview);
                return true;
            }

            var folderPath = field.GetCustomAttribute<FolderPathAttribute>();
            if (folderPath != null && prop.propertyType == SerializedPropertyType.String)
            {
                prop.stringValue = _DrawPathField(label, prop.stringValue, true, folderPath.AbsolutePath, folderPath.ParentFolder, null);
                return true;
            }

            var filePath = field.GetCustomAttribute<FilePathAttribute>();
            if (filePath != null && prop.propertyType == SerializedPropertyType.String)
            {
                prop.stringValue = _DrawPathField(label, prop.stringValue, false, filePath.AbsolutePath, filePath.ParentFolder, filePath.Extensions);
                return true;
            }

            var multiLine = field.GetCustomAttribute<MultiLinePropertyAttribute>();
            if (multiLine != null && prop.propertyType == SerializedPropertyType.String)
            {
                if (label != GUIContent.none)
                    EditorGUILayout.LabelField(label);
                prop.stringValue = EditorGUILayout.TextArea(prop.stringValue ?? string.Empty, GUILayout.MinHeight(multiLine.Lines * EditorGUIUtility.singleLineHeight));
                return true;
            }

            return false;
        }

        private static void _DrawNonSerializedField(OmiFieldInfo fieldInfo)
        {
            var field = fieldInfo.FieldInfo;
            object target = fieldInfo.Target.Target;
            object value = _TryGetFieldValue(field, target);
            GUIContent label = _BuildLabel(field, field.Name);

            _DrawValidationBoxes(target, field, value);

            bool canWrite = !field.IsInitOnly && !field.IsLiteral;
            bool isCompositeClass = _IsCompositeObjectType(field.FieldType);
            using (new EditorGUI.DisabledScope(!canWrite && !isCompositeClass))
            {
                EditorGUI.BeginChangeCheck();
                string pathKey = $"{fieldInfo.Target.Target.GetInstanceID()}_{field.Name}";
                object nextValue = _DrawObjectValue(label, value, field.FieldType, field, target, pathKey, fieldInfo.Target.Target);
                if (EditorGUI.EndChangeCheck())
                {
                    if (canWrite)
                    {
                        nextValue = _ClampNumericValue(field, nextValue);
                        Undo.RecordObject(fieldInfo.Target.Target, $"Edit {field.Name}");
                        field.SetValue(target, nextValue);
                        EditorUtility.SetDirty(fieldInfo.Target.Target);
                        _InvokeOnValueChanged(target, field, nextValue);
                    }
                    else if (isCompositeClass)
                    {
                        EditorUtility.SetDirty(fieldInfo.Target.Target);
                        fieldInfo.Target.SerializedObject.Update();
                        _InvokeOnValueChanged(target, field, value);
                    }
                }
            }
        }

        private static bool _IsCompositeObjectType(Type type)
        {
            if (type == null || type.IsPrimitive || type.IsEnum || type == typeof(string))
                return false;
            if (typeof(UnityEngine.Object).IsAssignableFrom(type))
                return false;
            if (type == typeof(Vector2) || type == typeof(Vector3) || type == typeof(Vector4)
                || type == typeof(Vector2Int) || type == typeof(Vector3Int)
                || type == typeof(Color) || type == typeof(Rect) || type == typeof(Bounds)
                || type == typeof(AnimationCurve))
                return false;
            return !type.IsValueType;
        }

        private static object _DrawObjectValue(GUIContent label, object value, Type type, MemberInfo member, object target, string pathKey = null, UnityEngine.Object rootTarget = null)
        {
            var drawerCtx = new OmiDrawerContext(rootTarget, target, member, null, type);
            if (OmiDrawerRegistry.TryDrawAttributes(member, label, drawerCtx))
                return value;

            if (OmiDrawerRegistry.TryDrawValue(type, label, value, drawerCtx, out object customNext))
                return customNext;

            var dropdown = member.GetCustomAttribute<ValueDropdownAttribute>();
            if (dropdown != null)
            {
                var items = OmiMemberResolver.ResolveDropdownItems(target, dropdown.ValuesGetter);
                if (items.Count > 0)
                {
                    int currentIndex = items.FindIndex(x => Equals(x.Value, value));
                    string[] labels = new string[items.Count];
                    for (int i = 0; i < items.Count; i++)
                        labels[i] = items[i].Label;
                    int nextIndex = EditorGUILayout.Popup(label, Mathf.Max(0, currentIndex), labels);
                    if (nextIndex >= 0 && nextIndex < items.Count)
                        return items[nextIndex].Value;
                }
            }

            var progressBar = member.GetCustomAttribute<ProgressBarAttribute>();
            if (progressBar != null && (type == typeof(float) || type == typeof(int) || type == typeof(double)))
            {
                double min = progressBar.Min;
                double max = progressBar.Max;
                if (!string.IsNullOrEmpty(progressBar.MinGetter))
                    OmiMemberResolver.TryGetDouble(target, progressBar.MinGetter, min, out min);
                if (!string.IsNullOrEmpty(progressBar.MaxGetter))
                    OmiMemberResolver.TryGetDouble(target, progressBar.MaxGetter, max, out max);

                double val = value != null ? Convert.ToDouble(value) : 0d;
                double next = _DrawProgressBar(label, val, min, max, progressBar);
                if (type == typeof(float)) return (float)next;
                if (type == typeof(int)) return Mathf.RoundToInt((float)next);
                return next;
            }

            var preview = member.GetCustomAttribute<PreviewFieldAttribute>();
            if (preview != null && typeof(UnityEngine.Object).IsAssignableFrom(type))
            {
                return _DrawPreviewField(label, value as UnityEngine.Object, type, preview);
            }

            return _DrawRawValueField(label, value, type, pathKey, rootTarget, 0);
        }

        private static object _DrawRawValueField(GUIContent label, object value, Type type, string pathKey = null, UnityEngine.Object rootTarget = null, int depth = 0)
        {
            if (type == typeof(int)) return EditorGUILayout.IntField(label, value is int i ? i : 0);
            if (type == typeof(long)) return EditorGUILayout.LongField(label, value is long l ? l : 0L);
            if (type == typeof(float)) return EditorGUILayout.FloatField(label, value is float f ? f : 0f);
            if (type == typeof(double)) return EditorGUILayout.DoubleField(label, value is double d ? d : 0d);
            if (type == typeof(bool)) return EditorGUILayout.Toggle(label, value is bool b && b);
            if (type == typeof(string)) return EditorGUILayout.TextField(label, value as string ?? string.Empty);
            if (type == typeof(Vector2)) return EditorGUILayout.Vector2Field(label, value is Vector2 v2 ? v2 : Vector2.zero);
            if (type == typeof(Vector3)) return EditorGUILayout.Vector3Field(label, value is Vector3 v3 ? v3 : Vector3.zero);
            if (type == typeof(Vector4)) return EditorGUILayout.Vector4Field(label, value is Vector4 v4 ? v4 : Vector4.zero);
            if (type == typeof(Vector2Int)) return EditorGUILayout.Vector2IntField(label, value is Vector2Int v2i ? v2i : Vector2Int.zero);
            if (type == typeof(Vector3Int)) return EditorGUILayout.Vector3IntField(label, value is Vector3Int v3i ? v3i : Vector3Int.zero);
            if (type == typeof(Color)) return EditorGUILayout.ColorField(label, value is Color c ? c : Color.white);
            if (type == typeof(Rect)) return EditorGUILayout.RectField(label, value is Rect r ? r : default);
            if (type == typeof(Bounds)) return EditorGUILayout.BoundsField(label, value is Bounds bd ? bd : default);
            if (type == typeof(AnimationCurve)) return EditorGUILayout.CurveField(label, value as AnimationCurve ?? new AnimationCurve());
            if (type.IsEnum) return EditorGUILayout.EnumPopup(label, value is Enum e ? e : (Enum)Enum.GetValues(type).GetValue(0));
            if (typeof(UnityEngine.Object).IsAssignableFrom(type)) return EditorGUILayout.ObjectField(label, value as UnityEngine.Object, type, true);

            if (value == null)
            {
                EditorGUILayout.LabelField(label, new GUIContent("null"));
                return null;
            }

            if (depth >= 6)
            {
                EditorGUILayout.LabelField(label, new GUIContent(value.ToString()));
                return value;
            }

            string key = string.IsNullOrEmpty(pathKey) ? $"{type.FullName}_{label.text}_{depth}" : pathKey;
            _ObjectFoldoutCache.TryGetValue(key, out bool expanded);

            if (value is IList list)
            {
                expanded = EditorGUILayout.Foldout(expanded, $"{label.text} ({list.Count})", true);
                _ObjectFoldoutCache[key] = expanded;
                if (expanded)
                {
                    EditorGUI.indentLevel++;
                    Type elemType = _GetCollectionElementType(value.GetType()) ?? typeof(object);
                    for (int i = 0; i < list.Count; i++)
                    {
                        object item = list[i];
                        Type itemType = item != null ? item.GetType() : elemType;
                        EditorGUI.BeginChangeCheck();
                        object nextItem = _DrawRawValueField(new GUIContent($"Element {i}"), item, itemType, $"{key}_{i}", rootTarget, depth + 1);
                        if (EditorGUI.EndChangeCheck() && !list.IsReadOnly)
                        {
                            if (rootTarget != null) Undo.RecordObject(rootTarget, $"Edit {label.text}[{i}]");
                            list[i] = nextItem;
                            if (rootTarget != null) EditorUtility.SetDirty(rootTarget);
                        }
                    }
                    EditorGUI.indentLevel--;
                }
                return value;
            }

            if (value is IEnumerable enumerable && !(value is string))
            {
                int count = 0;
                foreach (var _ in enumerable) count++;
                EditorGUILayout.LabelField(label, new GUIContent($"{type.Name} ({count} items)"));
                return value;
            }

            Type runtimeType = value.GetType();
            var fields = runtimeType.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            var drawableFields = new List<FieldInfo>();
            foreach (var f in fields)
            {
                if (f.IsDefined(typeof(HideInInspector), true) && !f.IsDefined(typeof(ShowInInspectorAttribute), true))
                    continue;
                if (f.IsPublic || f.IsDefined(typeof(SerializeField), true) || f.IsDefined(typeof(ShowInInspectorAttribute), true))
                    drawableFields.Add(f);
            }

            if (drawableFields.Count == 0)
            {
                EditorGUILayout.LabelField(label, new GUIContent(value.ToString()));
                return value;
            }

            expanded = EditorGUILayout.Foldout(expanded, label, true);
            _ObjectFoldoutCache[key] = expanded;
            if (expanded)
            {
                EditorGUI.indentLevel++;
                foreach (var f in drawableFields)
                {
                    object fVal = _TryGetFieldValue(f, value);
                    GUIContent fLabel = _BuildLabel(f, f.Name);
                    bool fReadOnly = f.IsInitOnly || f.IsLiteral || f.IsDefined(typeof(ReadOnlyAttribute), true);
                    using (new EditorGUI.DisabledScope(fReadOnly))
                    {
                        EditorGUI.BeginChangeCheck();
                        object nextFVal = _DrawRawValueField(fLabel, fVal, f.FieldType, $"{key}.{f.Name}", rootTarget, depth + 1);
                        if (EditorGUI.EndChangeCheck() && !fReadOnly)
                        {
                            if (rootTarget != null) Undo.RecordObject(rootTarget, $"Edit {f.Name}");
                            f.SetValue(value, nextFVal);
                            if (rootTarget != null) EditorUtility.SetDirty(rootTarget);
                        }
                    }
                }
                EditorGUI.indentLevel--;
            }

            return value;
        }

        private static void _DrawValueDropdownSerialized(SerializedProperty prop, FieldInfo field, GUIContent label, object target, ValueDropdownAttribute attr)
        {
            var items = OmiMemberResolver.ResolveDropdownItems(target, attr.ValuesGetter);
            if (items.Count == 0)
            {
                EditorGUILayout.PropertyField(prop, label, true);
                return;
            }

            object currentVal = _TryGetFieldValue(field, target);
            int currentIndex = items.FindIndex(x => Equals(x.Value, currentVal));
            string[] labels = new string[items.Count];
            for (int i = 0; i < items.Count; i++)
                labels[i] = items[i].Label;

            int nextIndex = EditorGUILayout.Popup(label, Mathf.Max(0, currentIndex), labels);
            if (nextIndex >= 0 && nextIndex < items.Count && nextIndex != currentIndex)
            {
                object selected = items[nextIndex].Value;
                switch (prop.propertyType)
                {
                    case SerializedPropertyType.Integer:
                        prop.intValue = Convert.ToInt32(selected);
                        break;
                    case SerializedPropertyType.Float:
                        prop.floatValue = Convert.ToSingle(selected);
                        break;
                    case SerializedPropertyType.String:
                        prop.stringValue = selected?.ToString() ?? string.Empty;
                        break;
                    case SerializedPropertyType.Boolean:
                        prop.boolValue = Convert.ToBoolean(selected);
                        break;
                    case SerializedPropertyType.Enum:
                        if (selected is Enum e)
                            prop.enumValueIndex = Array.IndexOf(Enum.GetValues(e.GetType()), e);
                        break;
                    case SerializedPropertyType.ObjectReference:
                        prop.objectReferenceValue = selected as UnityEngine.Object;
                        break;
                    default:
                        field.SetValue(target, selected);
                        EditorUtility.SetDirty(prop.serializedObject.targetObject);
                        break;
                }
            }
        }

        private static double _DrawProgressBar(GUIContent label, double value, double min, double max, ProgressBarAttribute attr)
        {
            Rect rect = EditorGUILayout.GetControlRect(label != GUIContent.none, Mathf.Max(attr.Height, EditorGUIUtility.singleLineHeight));
            if (label != GUIContent.none)
                rect = EditorGUI.PrefixLabel(rect, label);

            double range = Math.Max(1e-6, max - min);
            float t = Mathf.Clamp01((float)((value - min) / range));

            EditorGUI.DrawRect(rect, new Color(0.15f, 0.15f, 0.15f, 1f));
            Rect fillRect = new Rect(rect.x + 1f, rect.y + 1f, (rect.width - 2f) * t, rect.height - 2f);
            EditorGUI.DrawRect(fillRect, new Color(attr.R, attr.G, attr.B, 1f));

            if (attr.DrawValueLabel)
            {
                var style = new GUIStyle(EditorStyles.miniBoldLabel) { alignment = TextAnchor.MiddleCenter };
                GUI.Label(rect, $"{value:0.##} / {max:0.##}", style);
            }

            if (GUI.enabled && (Event.current.type == EventType.MouseDown || Event.current.type == EventType.MouseDrag) && rect.Contains(Event.current.mousePosition))
            {
                float mouseT = Mathf.Clamp01((Event.current.mousePosition.x - rect.x) / Mathf.Max(1f, rect.width));
                value = min + mouseT * range;
                GUI.changed = true;
                Event.current.Use();
            }

            return value;
        }

        private static Vector2 _DrawMinMaxSlider(GUIContent label, Vector2 value, float minLimit, float maxLimit, bool showFields, bool isInt)
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                if (label != GUIContent.none)
                    EditorGUILayout.PrefixLabel(label);

                if (showFields)
                {
                    value.x = isInt
                        ? EditorGUILayout.IntField(Mathf.RoundToInt(value.x), GUILayout.Width(48f))
                        : EditorGUILayout.FloatField(value.x, GUILayout.Width(48f));
                }

                float minVal = value.x;
                float maxVal = value.y;
                EditorGUILayout.MinMaxSlider(ref minVal, ref maxVal, minLimit, maxLimit);
                value.x = Mathf.Clamp(minVal, minLimit, maxLimit);
                value.y = Mathf.Clamp(maxVal, value.x, maxLimit);

                if (showFields)
                {
                    value.y = isInt
                        ? EditorGUILayout.IntField(Mathf.RoundToInt(value.y), GUILayout.Width(48f))
                        : EditorGUILayout.FloatField(value.y, GUILayout.Width(48f));
                }
            }
            return value;
        }

        private static int _DrawEnumToggleButtons(GUIContent label, int selectedIndex, string[] names)
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                if (label != GUIContent.none)
                    EditorGUILayout.PrefixLabel(label);
                return GUILayout.Toolbar(Mathf.Clamp(selectedIndex, 0, Math.Max(0, names.Length - 1)), names);
            }
        }

        private static UnityEngine.Object _DrawPreviewField(GUIContent label, UnityEngine.Object obj, Type type, PreviewFieldAttribute attr)
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                if (label != GUIContent.none)
                    EditorGUILayout.PrefixLabel(label);

                if (attr.Alignment == ObjectFieldAlignment.Right || attr.Alignment == ObjectFieldAlignment.Center)
                    GUILayout.FlexibleSpace();

                var result = EditorGUILayout.ObjectField(obj, type, true, GUILayout.Width(attr.Height), GUILayout.Height(attr.Height));

                if (attr.Alignment == ObjectFieldAlignment.Left || attr.Alignment == ObjectFieldAlignment.Center)
                    GUILayout.FlexibleSpace();

                return result;
            }
        }

        private static string _DrawPathField(GUIContent label, string value, bool isFolder, bool absolutePath, string parentFolder, string extensions)
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                value = EditorGUILayout.TextField(label, value ?? string.Empty);
                if (GUILayout.Button("...", GUILayout.Width(28f)))
                {
                    string startDir = string.IsNullOrEmpty(parentFolder) ? Application.dataPath : parentFolder;
                    string chosen = isFolder
                        ? EditorUtility.OpenFolderPanel("Select Folder", startDir, string.Empty)
                        : EditorUtility.OpenFilePanel("Select File", startDir, extensions ?? string.Empty);

                    if (!string.IsNullOrEmpty(chosen))
                    {
                        if (!absolutePath && chosen.StartsWith(Application.dataPath, StringComparison.OrdinalIgnoreCase))
                            chosen = "Assets" + chosen.Substring(Application.dataPath.Length);
                        value = chosen;
                        GUI.changed = true;
                    }
                }
            }
            return value;
        }

        private static void _DrawInlineEditor(OmiFieldInfo fieldInfo, UnityEngine.Object obj, bool defaultExpanded)
        {
            string key = $"{fieldInfo.Target.Target.GetInstanceID()}_{fieldInfo.Name}";
            if (!_InlineEditorExpanded.TryGetValue(key, out bool expanded))
                expanded = defaultExpanded;

            expanded = EditorGUILayout.Foldout(expanded, $"{obj.name} ({obj.GetType().Name})", true);
            _InlineEditorExpanded[key] = expanded;
            if (!expanded)
                return;

            int id = obj.GetInstanceID();
            if (!_InlineEditorCache.TryGetValue(id, out var editor) || editor == null || editor.target != obj)
            {
                if (editor != null)
                    UnityEngine.Object.DestroyImmediate(editor);
                editor = UnityEditor.Editor.CreateEditor(obj);
                _InlineEditorCache[id] = editor;
            }

            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                editor.OnInspectorGUI();
            }
        }

        private static void _DrawValidationBoxes(object target, MemberInfo member, object value)
        {
            var req = member.GetCustomAttribute<RequiredAttribute>();
            if (req != null)
            {
                bool missing = value == null
                    || (value is UnityEngine.Object uo && uo == null)
                    || (value is string s && string.IsNullOrEmpty(s));
                if (missing)
                {
                    string msg = string.IsNullOrEmpty(req.ErrorMessage)
                        ? $"{ObjectNames.NicifyVariableName(member.Name)} is required."
                        : req.ErrorMessage;
                    EditorGUILayout.HelpBox(msg, OmiMemberResolver.ToUnityMessageType(req.MessageType));
                }
            }

            foreach (var valAttr in member.GetCustomAttributes<ValidateInputAttribute>())
            {
                string msg = string.IsNullOrEmpty(valAttr.DefaultMessage)
                    ? $"{ObjectNames.NicifyVariableName(member.Name)} failed validation ({valAttr.Condition})."
                    : valAttr.DefaultMessage;
                if (!OmiMemberResolver.Validate(target, valAttr.Condition, value, ref msg))
                {
                    EditorGUILayout.HelpBox(msg, OmiMemberResolver.ToUnityMessageType(valAttr.MessageType));
                }
            }
        }

        private static void _ClampSerializedProperty(MemberInfo member, SerializedProperty prop)
        {
            var minAttr = member.GetCustomAttribute<MinValueAttribute>();
            var maxAttr = member.GetCustomAttribute<MaxValueAttribute>();
            if (minAttr == null && maxAttr == null)
                return;

            if (prop.propertyType == SerializedPropertyType.Float)
            {
                double v = prop.floatValue;
                if (minAttr != null && v < minAttr.MinValue) v = minAttr.MinValue;
                if (maxAttr != null && v > maxAttr.MaxValue) v = maxAttr.MaxValue;
                prop.floatValue = (float)v;
            }
            else if (prop.propertyType == SerializedPropertyType.Integer)
            {
                double v = prop.intValue;
                if (minAttr != null && v < minAttr.MinValue) v = minAttr.MinValue;
                if (maxAttr != null && v > maxAttr.MaxValue) v = maxAttr.MaxValue;
                prop.intValue = (int)Math.Round(v);
            }
        }

        private static object _ClampNumericValue(MemberInfo member, object value)
        {
            if (value == null)
                return null;

            var minAttr = member.GetCustomAttribute<MinValueAttribute>();
            var maxAttr = member.GetCustomAttribute<MaxValueAttribute>();
            if (minAttr == null && maxAttr == null)
                return value;

            if (value is float f)
            {
                if (minAttr != null && f < minAttr.MinValue) f = (float)minAttr.MinValue;
                if (maxAttr != null && f > maxAttr.MaxValue) f = (float)maxAttr.MaxValue;
                return f;
            }
            if (value is int i)
            {
                if (minAttr != null && i < minAttr.MinValue) i = (int)Math.Round(minAttr.MinValue);
                if (maxAttr != null && i > maxAttr.MaxValue) i = (int)Math.Round(maxAttr.MaxValue);
                return i;
            }
            if (value is double d)
            {
                if (minAttr != null && d < minAttr.MinValue) d = minAttr.MinValue;
                if (maxAttr != null && d > maxAttr.MaxValue) d = maxAttr.MaxValue;
                return d;
            }
            return value;
        }

        private static void _InvokeOnValueChanged(object target, MemberInfo member, object newValue)
        {
            foreach (var attr in member.GetCustomAttributes<OnValueChangedAttribute>())
            {
                OmiMemberResolver.InvokeAction(target, attr.Action, newValue);
            }
        }

        private static object _TryGetFieldValue(FieldInfo field, object target)
        {
            try
            {
                return field.GetValue(target);
            }
            catch
            {
                return null;
            }
        }

        private static object _GetDefaultValue(Type type)
        {
            if (type == typeof(string)) return string.Empty;
            return type.IsValueType ? Activator.CreateInstance(type) : null;
        }
    }
}
