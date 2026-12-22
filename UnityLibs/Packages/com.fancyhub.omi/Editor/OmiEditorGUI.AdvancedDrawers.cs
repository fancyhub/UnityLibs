/*************************************************************************************
 * Author  : cunyu.fan
 * Title   : Omi Advanced Drawers
 * Desc    : PropertyRange, DisplayAsString, ToggleLeft, EnumPaging, AssetsOnly,
 *           SceneObjectsOnly, ChildGameObjectsOnly, DelayedProperty, Wrap,
 *           InlineProperty, ListDrawerSettings, TableList, Searchable,
 *           AssetList, AssetSelector, ColorPalette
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
        private static readonly Dictionary<string, int> _ListPageCache = new Dictionary<string, int>();
        private static readonly Dictionary<string, bool> _ListExpandCache = new Dictionary<string, bool>();
        private static readonly Dictionary<string, string> _ListSearchCache = new Dictionary<string, string>();
        private static readonly Dictionary<string, Vector2> _TableScrollCache = new Dictionary<string, Vector2>();

        private static readonly Color[] _DefaultPaletteColors = new[]
        {
            new Color(0.95f, 0.26f, 0.21f), new Color(0.91f, 0.12f, 0.39f), new Color(0.61f, 0.15f, 0.69f),
            new Color(0.40f, 0.23f, 0.72f), new Color(0.25f, 0.32f, 0.71f), new Color(0.13f, 0.59f, 0.95f),
            new Color(0.00f, 0.74f, 0.83f), new Color(0.00f, 0.59f, 0.53f), new Color(0.30f, 0.69f, 0.31f),
            new Color(0.55f, 0.76f, 0.29f), new Color(1.00f, 0.92f, 0.23f), new Color(1.00f, 0.76f, 0.03f),
            new Color(1.00f, 0.60f, 0.00f), new Color(1.00f, 0.34f, 0.13f), new Color(0.47f, 0.33f, 0.28f),
            new Color(0.62f, 0.62f, 0.62f), new Color(0.38f, 0.49f, 0.55f), Color.white, Color.black,
        };

        private static bool _TryDrawAdvancedSerializedField(SerializedProperty prop, FieldInfo field, GUIContent label, object target)
        {
            if (field.IsDefined(typeof(DisplayAsStringAttribute), true))
            {
                object val = _TryGetFieldValue(field, target);
                EditorGUILayout.LabelField(label, new GUIContent(val != null ? val.ToString() : "null"));
                return true;
            }

            if (field.IsDefined(typeof(ToggleLeftAttribute), true) && prop.propertyType == SerializedPropertyType.Boolean)
            {
                prop.boolValue = EditorGUILayout.ToggleLeft(label, prop.boolValue);
                return true;
            }

            if (field.IsDefined(typeof(EnumPagingAttribute), true) && prop.propertyType == SerializedPropertyType.Enum)
            {
                _DrawEnumPaging(prop, label);
                return true;
            }

            var propRange = field.GetCustomAttribute<PropertyRangeAttribute>();
            if (propRange != null && (prop.propertyType == SerializedPropertyType.Float || prop.propertyType == SerializedPropertyType.Integer))
            {
                double min = propRange.Min;
                double max = propRange.Max;
                if (!string.IsNullOrEmpty(propRange.MinGetter))
                    OmiMemberResolver.TryGetDouble(target, propRange.MinGetter, min, out min);
                if (!string.IsNullOrEmpty(propRange.MaxGetter))
                    OmiMemberResolver.TryGetDouble(target, propRange.MaxGetter, max, out max);

                if (prop.propertyType == SerializedPropertyType.Float)
                    prop.floatValue = EditorGUILayout.Slider(label, prop.floatValue, (float)min, (float)max);
                else
                    prop.intValue = EditorGUILayout.IntSlider(label, prop.intValue, Mathf.RoundToInt((float)min), Mathf.RoundToInt((float)max));
                return true;
            }

            if (field.IsDefined(typeof(DelayedPropertyAttribute), true))
            {
                if (prop.propertyType == SerializedPropertyType.String)
                {
                    prop.stringValue = EditorGUILayout.DelayedTextField(label, prop.stringValue);
                    return true;
                }
                if (prop.propertyType == SerializedPropertyType.Integer)
                {
                    prop.intValue = EditorGUILayout.DelayedIntField(label, prop.intValue);
                    return true;
                }
                if (prop.propertyType == SerializedPropertyType.Float)
                {
                    prop.floatValue = EditorGUILayout.DelayedFloatField(label, prop.floatValue);
                    return true;
                }
            }

            if (prop.propertyType == SerializedPropertyType.ObjectReference)
            {
                if (field.IsDefined(typeof(AssetsOnlyAttribute), true))
                {
                    prop.objectReferenceValue = EditorGUILayout.ObjectField(label, prop.objectReferenceValue, field.FieldType, false);
                    return true;
                }

                if (field.IsDefined(typeof(SceneObjectsOnlyAttribute), true))
                {
                    var next = EditorGUILayout.ObjectField(label, prop.objectReferenceValue, field.FieldType, true);
                    if (next == null || !EditorUtility.IsPersistent(next))
                        prop.objectReferenceValue = next;
                    else
                        Debug.LogWarning($"[Omi] {field.Name} only accepts scene objects.");
                    return true;
                }

                var childOnly = field.GetCustomAttribute<ChildGameObjectsOnlyAttribute>();
                if (childOnly != null)
                {
                    _DrawChildGameObjectsOnly(prop, field, label, target, childOnly.IncludeSelf);
                    return true;
                }

                var assetSelector = field.GetCustomAttribute<AssetSelectorAttribute>();
                if (assetSelector != null)
                {
                    _DrawAssetSelector(prop, field, label, assetSelector);
                    return true;
                }
            }

            var colorPalette = field.GetCustomAttribute<ColorPaletteAttribute>();
            if (colorPalette != null && prop.propertyType == SerializedPropertyType.Color)
            {
                _DrawColorPalette(prop, label, colorPalette);
                return true;
            }

            var inlineProp = field.GetCustomAttribute<InlinePropertyAttribute>() ?? field.FieldType.GetCustomAttribute<InlinePropertyAttribute>();
            if (inlineProp != null && prop.propertyType == SerializedPropertyType.Generic && !prop.isArray)
            {
                _DrawInlineProperty(prop, label, inlineProp);
                return true;
            }

            if (prop.isArray && prop.propertyType != SerializedPropertyType.String)
            {
                var assetList = field.GetCustomAttribute<AssetListAttribute>();
                if (assetList != null)
                {
                    _DrawAssetList(prop, field, label, assetList);
                    return true;
                }

                var tableList = field.GetCustomAttribute<TableListAttribute>();
                if (tableList != null)
                {
                    _DrawTableList(prop, field, label, tableList);
                    return true;
                }

                var listSettings = field.GetCustomAttribute<ListDrawerSettingsAttribute>();
                bool searchable = field.IsDefined(typeof(SearchableAttribute), true);
                if (listSettings != null || searchable)
                {
                    _DrawCustomList(prop, label, listSettings, searchable);
                    return true;
                }
            }

            return false;
        }

        private static void _WrapSerializedProperty(MemberInfo member, SerializedProperty prop)
        {
            var wrap = member.GetCustomAttribute<WrapAttribute>();
            if (wrap == null || wrap.Max <= wrap.Min)
                return;

            double range = wrap.Max - wrap.Min;
            if (prop.propertyType == SerializedPropertyType.Float)
            {
                double v = prop.floatValue;
                v = wrap.Min + (((v - wrap.Min) % range) + range) % range;
                prop.floatValue = (float)v;
            }
            else if (prop.propertyType == SerializedPropertyType.Integer)
            {
                int min = Mathf.RoundToInt((float)wrap.Min);
                int r = Mathf.Max(1, Mathf.RoundToInt((float)range));
                int v = prop.intValue;
                prop.intValue = min + (((v - min) % r) + r) % r;
            }
        }

        private static void _DrawEnumPaging(SerializedProperty prop, GUIContent label)
        {
            int count = prop.enumDisplayNames != null ? prop.enumDisplayNames.Length : 0;
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.PropertyField(prop, label);
                if (count > 0)
                {
                    if (GUILayout.Button("<", EditorStyles.miniButtonLeft, GUILayout.Width(22f)))
                        prop.enumValueIndex = (prop.enumValueIndex - 1 + count) % count;
                    if (GUILayout.Button(">", EditorStyles.miniButtonRight, GUILayout.Width(22f)))
                        prop.enumValueIndex = (prop.enumValueIndex + 1) % count;
                }
            }
        }

        private static void _DrawChildGameObjectsOnly(SerializedProperty prop, FieldInfo field, GUIContent label, object target, bool includeSelf)
        {
            Transform root = target is Component comp ? comp.transform : (target is GameObject go ? go.transform : null);
            if (root == null)
            {
                EditorGUILayout.PropertyField(prop, label);
                return;
            }

            var candidates = new List<UnityEngine.Object> { null };
            var names = new List<string> { "None" };

            if (field.FieldType == typeof(GameObject))
            {
                foreach (var tr in root.GetComponentsInChildren<Transform>(true))
                {
                    if (!includeSelf && tr == root) continue;
                    candidates.Add(tr.gameObject);
                    names.Add(tr == root ? $"{tr.name} (Self)" : tr.name);
                }
            }
            else if (typeof(Component).IsAssignableFrom(field.FieldType))
            {
                foreach (var c in root.GetComponentsInChildren(field.FieldType, true))
                {
                    if (!includeSelf && c.transform == root) continue;
                    candidates.Add(c);
                    names.Add(c.transform == root ? $"{c.name} (Self)" : c.name);
                }
            }

            int curIdx = Mathf.Max(0, candidates.IndexOf(prop.objectReferenceValue));
            int nextIdx = EditorGUILayout.Popup(label, curIdx, names.ToArray());
            if (nextIdx != curIdx && nextIdx >= 0 && nextIdx < candidates.Count)
                prop.objectReferenceValue = candidates[nextIdx];
        }

        private static void _DrawAssetSelector(SerializedProperty prop, FieldInfo field, GUIContent label, AssetSelectorAttribute attr)
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                prop.objectReferenceValue = EditorGUILayout.ObjectField(label, prop.objectReferenceValue, field.FieldType, false);
                if (GUILayout.Button("Select", EditorStyles.miniButton, GUILayout.Width(50f)))
                {
                    string filter = string.IsNullOrEmpty(attr.Filter) ? $"t:{field.FieldType.Name}" : attr.Filter;
                    string[] folders = string.IsNullOrEmpty(attr.Paths) ? null : attr.Paths.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
                    string[] guids = folders != null ? AssetDatabase.FindAssets(filter, folders) : AssetDatabase.FindAssets(filter);

                    var menu = new GenericMenu();
                    menu.AddItem(new GUIContent("None"), prop.objectReferenceValue == null, () =>
                    {
                        prop.serializedObject.Update();
                        prop.objectReferenceValue = null;
                        prop.serializedObject.ApplyModifiedProperties();
                    });

                    int limit = Mathf.Min(guids.Length, 100);
                    for (int i = 0; i < limit; i++)
                    {
                        string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                        var asset = AssetDatabase.LoadAssetAtPath(path, field.FieldType);
                        if (asset == null) continue;
                        bool selected = prop.objectReferenceValue == asset;
                        menu.AddItem(new GUIContent(asset.name), selected, () =>
                        {
                            prop.serializedObject.Update();
                            prop.objectReferenceValue = asset;
                            prop.serializedObject.ApplyModifiedProperties();
                        });
                    }
                    menu.ShowAsContext();
                }
            }
        }

        private static void _DrawColorPalette(SerializedProperty prop, GUIContent label, ColorPaletteAttribute attr)
        {
            prop.colorValue = EditorGUILayout.ColorField(label, prop.colorValue, true, attr.ShowAlpha, attr.HDR);
            Rect rowRect = EditorGUILayout.GetControlRect(false, 18f);
            rowRect = EditorGUI.IndentedRect(rowRect);
            float swatchW = Mathf.Max(14f, rowRect.width / _DefaultPaletteColors.Length);
            for (int i = 0; i < _DefaultPaletteColors.Length; i++)
            {
                Rect r = new Rect(rowRect.x + i * swatchW, rowRect.y, swatchW - 2f, rowRect.height);
                EditorGUI.DrawRect(r, _DefaultPaletteColors[i]);
                if (Event.current.type == EventType.MouseDown && r.Contains(Event.current.mousePosition))
                {
                    Color c = _DefaultPaletteColors[i];
                    if (!attr.ShowAlpha) c.a = 1f;
                    prop.colorValue = c;
                    GUI.changed = true;
                    Event.current.Use();
                }
            }
        }

        private static void _DrawInlineProperty(SerializedProperty prop, GUIContent label, InlinePropertyAttribute attr)
        {
            float prevLW = EditorGUIUtility.labelWidth;
            if (attr.LabelWidth > 0f)
                EditorGUIUtility.labelWidth = attr.LabelWidth;

            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                if (label != GUIContent.none)
                    EditorGUILayout.LabelField(label, EditorStyles.boldLabel);

                var iter = prop.Copy();
                var end = prop.GetEndProperty();
                bool enterChildren = true;
                while (iter.NextVisible(enterChildren) && !SerializedProperty.EqualContents(iter, end))
                {
                    enterChildren = false;
                    EditorGUILayout.PropertyField(iter, true);
                }
            }

            if (attr.LabelWidth > 0f)
                EditorGUIUtility.labelWidth = prevLW;
        }

        private static void _DrawCustomList(SerializedProperty prop, GUIContent label, ListDrawerSettingsAttribute settings, bool searchable)
        {
            string key = $"{prop.serializedObject.targetObject.GetInstanceID()}_{prop.propertyPath}";
            if (!_ListExpandCache.TryGetValue(key, out bool expanded))
                expanded = settings == null || settings.Expanded;

            bool readOnly = settings != null && settings.IsReadOnly;
            bool hideAdd = readOnly || (settings != null && settings.HideAddButton);
            bool hideRemove = readOnly || (settings != null && settings.HideRemoveButton);
            bool showPaging = settings != null && settings.ShowPaging;
            int perPage = settings != null && settings.NumberOfItemsPerPage > 0 ? settings.NumberOfItemsPerPage : 10;

            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    expanded = EditorGUILayout.Foldout(expanded, $"{label.text} ({prop.arraySize})", true, EditorStyles.foldoutHeader);
                    _ListExpandCache[key] = expanded;
                    GUILayout.FlexibleSpace();
                    if (!hideAdd && GUILayout.Button("+", EditorStyles.miniButton, GUILayout.Width(24f)))
                    {
                        prop.InsertArrayElementAtIndex(prop.arraySize);
                    }
                }

                if (!expanded)
                    return;

                string search = string.Empty;
                if (searchable)
                {
                    _ListSearchCache.TryGetValue(key, out search);
                    search = EditorGUILayout.TextField(search ?? string.Empty, EditorStyles.toolbarSearchField);
                    _ListSearchCache[key] = search;
                }

                int total = prop.arraySize;
                int startIdx = 0;
                int endIdx = total;
                if (showPaging && total > perPage)
                {
                    int totalPages = Mathf.CeilToInt((float)total / perPage);
                    _ListPageCache.TryGetValue(key, out int page);
                    page = Mathf.Clamp(page, 0, totalPages - 1);
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        if (GUILayout.Button("<", EditorStyles.miniButtonLeft, GUILayout.Width(24f))) page = Mathf.Max(0, page - 1);
                        EditorGUILayout.LabelField($"Page {page + 1} / {totalPages}", new GUIStyle(EditorStyles.centeredGreyMiniLabel));
                        if (GUILayout.Button(">", EditorStyles.miniButtonRight, GUILayout.Width(24f))) page = Mathf.Min(totalPages - 1, page + 1);
                    }
                    _ListPageCache[key] = page;
                    startIdx = page * perPage;
                    endIdx = Mathf.Min(total, startIdx + perPage);
                }

                int removeIdx = -1;
                for (int i = startIdx; i < endIdx; i++)
                {
                    var elem = prop.GetArrayElementAtIndex(i);
                    if (!string.IsNullOrEmpty(search) && !_SerializedPropertyMatchesSearch(elem, search))
                        continue;

                    string elemLabel = settings != null && !string.IsNullOrEmpty(settings.ListElementLabelName)
                        ? _GetSubPropertyText(elem, settings.ListElementLabelName, $"Element {i}")
                        : (settings != null && settings.ShowIndexLabels ? $"[{i}]" : $"Element {i}");

                    using (new EditorGUILayout.HorizontalScope())
                    {
                        using (new EditorGUI.DisabledScope(readOnly))
                        {
                            EditorGUILayout.PropertyField(elem, new GUIContent(elemLabel), true);
                        }
                        if (!hideRemove && GUILayout.Button("-", EditorStyles.miniButton, GUILayout.Width(22f)))
                            removeIdx = i;
                    }
                }

                if (removeIdx >= 0)
                    prop.DeleteArrayElementAtIndex(removeIdx);
            }
        }

        private static void _DrawTableList(SerializedProperty prop, FieldInfo field, GUIContent label, TableListAttribute attr)
        {
            string key = $"{prop.serializedObject.targetObject.GetInstanceID()}_{prop.propertyPath}_table";
            if (!_ListExpandCache.TryGetValue(key, out bool expanded))
                expanded = attr.Expanded;

            Type elemType = _GetCollectionElementType(field.FieldType);
            var columns = _CollectTableColumns(elemType);

            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    expanded = EditorGUILayout.Foldout(expanded, $"{label.text} ({prop.arraySize})", true, EditorStyles.foldoutHeader);
                    _ListExpandCache[key] = expanded;
                    GUILayout.FlexibleSpace();
                    if (!attr.IsReadOnly && GUILayout.Button("+ Add Row", EditorStyles.miniButton, GUILayout.Width(72f)))
                    {
                        prop.InsertArrayElementAtIndex(prop.arraySize);
                        _ListExpandCache[key] = true;
                        expanded = true;
                    }
                }

                if (!expanded)
                    return;

                if (columns.Count == 0)
                {
                    EditorGUILayout.PropertyField(prop, label, true);
                    return;
                }

                using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
                {
                    if (attr.ShowIndexLabels)
                        GUILayout.Label("#", EditorStyles.boldLabel, GUILayout.Width(28f));
                    foreach (var col in columns)
                    {
                        if (col.Width > 0)
                            GUILayout.Label(col.Header, EditorStyles.boldLabel, GUILayout.Width(col.Width));
                        else
                            GUILayout.Label(col.Header, EditorStyles.boldLabel, GUILayout.MinWidth(60f), GUILayout.ExpandWidth(true));
                    }
                    if (!attr.IsReadOnly)
                        GUILayout.Label(GUIContent.none, GUILayout.Width(24f));
                }

                bool useScroll = attr.MaxScrollViewHeight > 0 || attr.MinScrollViewHeight > 0;
                if (useScroll)
                {
                    _TableScrollCache.TryGetValue(key, out var scroll);
                    var opts = new List<GUILayoutOption>();
                    if (attr.MinScrollViewHeight > 0) opts.Add(GUILayout.MinHeight(attr.MinScrollViewHeight));
                    if (attr.MaxScrollViewHeight > 0) opts.Add(GUILayout.MaxHeight(attr.MaxScrollViewHeight));
                    scroll = EditorGUILayout.BeginScrollView(scroll, opts.ToArray());
                    _TableScrollCache[key] = scroll;
                }

                int removeIdx = -1;
                for (int i = 0; i < prop.arraySize; i++)
                {
                    var row = prop.GetArrayElementAtIndex(i);
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        if (attr.ShowIndexLabels)
                            GUILayout.Label(i.ToString(), EditorStyles.miniLabel, GUILayout.Width(28f));

                        using (new EditorGUI.DisabledScope(attr.IsReadOnly))
                        {
                            foreach (var col in columns)
                            {
                                var cell = row.FindPropertyRelative(col.FieldName);
                                if (cell == null)
                                {
                                    GUILayout.Label("-", GUILayout.Width(col.Width > 0 ? col.Width : 60f));
                                    continue;
                                }

                                if (col.Width > 0)
                                    EditorGUILayout.PropertyField(cell, GUIContent.none, GUILayout.Width(col.Width));
                                else
                                    EditorGUILayout.PropertyField(cell, GUIContent.none, GUILayout.MinWidth(60f), GUILayout.ExpandWidth(true));
                            }
                        }

                        if (!attr.IsReadOnly && GUILayout.Button("x", EditorStyles.miniButton, GUILayout.Width(22f)))
                            removeIdx = i;
                    }
                }

                if (useScroll)
                    EditorGUILayout.EndScrollView();

                if (removeIdx >= 0)
                    prop.DeleteArrayElementAtIndex(removeIdx);
            }
        }

        private static void _DrawAssetList(SerializedProperty prop, FieldInfo field, GUIContent label, AssetListAttribute attr)
        {
            Type elemType = _GetCollectionElementType(field.FieldType);
            if (elemType == null || !typeof(UnityEngine.Object).IsAssignableFrom(elemType))
            {
                EditorGUILayout.PropertyField(prop, label, true);
                return;
            }

            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    EditorGUILayout.LabelField($"{label.text} ({prop.arraySize})", EditorStyles.boldLabel);
                    if (GUILayout.Button("Populate", EditorStyles.miniButton, GUILayout.Width(68f)))
                    {
                        string filter = $"t:{elemType.Name}";
                        string[] folders = string.IsNullOrEmpty(attr.Path) ? null : new[] { attr.Path };
                        string[] guids = folders != null ? AssetDatabase.FindAssets(filter, folders) : AssetDatabase.FindAssets(filter);
                        prop.ClearArray();
                        foreach (var guid in guids)
                        {
                            string p = AssetDatabase.GUIDToAssetPath(guid);
                            var asset = AssetDatabase.LoadAssetAtPath(p, elemType);
                            if (asset == null) continue;
                            if (!string.IsNullOrEmpty(attr.AssetNamePrefix) && !asset.name.StartsWith(attr.AssetNamePrefix, StringComparison.OrdinalIgnoreCase))
                                continue;
                            int idx = prop.arraySize;
                            prop.InsertArrayElementAtIndex(idx);
                            prop.GetArrayElementAtIndex(idx).objectReferenceValue = asset;
                        }
                    }
                }
                EditorGUILayout.PropertyField(prop, GUIContent.none, true);
            }
        }

        private struct TableColumnInfo
        {
            public string FieldName;
            public string Header;
            public int Width;
        }

        private static List<TableColumnInfo> _CollectTableColumns(Type elemType)
        {
            var cols = new List<TableColumnInfo>();
            if (elemType == null)
                return cols;

            var fields = elemType.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            foreach (var f in fields)
            {
                if (f.IsDefined(typeof(HideInTablesAttribute), true) || f.IsDefined(typeof(HideInInspector), true))
                    continue;
                if (!f.IsPublic && !f.IsDefined(typeof(SerializeField), true))
                    continue;

                var labelAttr = f.GetCustomAttribute<LabelTextAttribute>();
                var widthAttr = f.GetCustomAttribute<TableColumnWidthAttribute>();
                cols.Add(new TableColumnInfo
                {
                    FieldName = f.Name,
                    Header = labelAttr != null ? labelAttr.Text : ObjectNames.NicifyVariableName(f.Name),
                    Width = widthAttr != null ? widthAttr.Width : 0,
                });
            }
            return cols;
        }

        private static Type _GetCollectionElementType(Type type)
        {
            if (type == null) return null;
            if (type.IsArray) return type.GetElementType();
            if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(List<>))
                return type.GetGenericArguments()[0];
            return null;
        }

        private static string _GetSubPropertyText(SerializedProperty elem, string subPropName, string fallback)
        {
            var sub = elem.FindPropertyRelative(subPropName);
            if (sub == null) return fallback;
            switch (sub.propertyType)
            {
                case SerializedPropertyType.String: return string.IsNullOrEmpty(sub.stringValue) ? fallback : sub.stringValue;
                case SerializedPropertyType.Integer: return sub.intValue.ToString();
                case SerializedPropertyType.Float: return sub.floatValue.ToString("0.##");
                case SerializedPropertyType.Enum: return sub.enumDisplayNames[Mathf.Clamp(sub.enumValueIndex, 0, sub.enumDisplayNames.Length - 1)];
                default: return fallback;
            }
        }

        private static bool _SerializedPropertyMatchesSearch(SerializedProperty prop, string search)
        {
            if (prop.propertyType == SerializedPropertyType.String)
                return prop.stringValue != null && prop.stringValue.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0;
            if (prop.propertyType == SerializedPropertyType.ObjectReference)
                return prop.objectReferenceValue != null && prop.objectReferenceValue.name.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0;
            if (prop.propertyType == SerializedPropertyType.Generic)
            {
                var iter = prop.Copy();
                var end = prop.GetEndProperty();
                bool enter = true;
                while (iter.NextVisible(enter) && !SerializedProperty.EqualContents(iter, end))
                {
                    enter = false;
                    if (iter.propertyType == SerializedPropertyType.String && iter.stringValue != null && iter.stringValue.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0)
                        return true;
                }
                return false;
            }
            return true;
        }
    }
}
