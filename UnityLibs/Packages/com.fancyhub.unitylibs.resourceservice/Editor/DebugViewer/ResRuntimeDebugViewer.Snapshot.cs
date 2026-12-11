using System;
using System.Collections.Generic;
using FH.Ed;
using UnityEditor;
using UnityEditor.IMGUI.Controls;
using UnityEngine;

namespace FH
{
    public sealed partial class ResRuntimeDebugViewer
    {        
        private sealed class ResRuntimeSnapshot
        {
            private const float CTableRowHeight = 20;
            private static readonly GUIContent[] CTabContents =
            {
                new GUIContent("Res"),
                new GUIContent("Bundle"),
                new GUIContent("Manifest"),
            };

            private readonly ResView _ResView = new();
            private readonly BundleView _BundleView = new();
            private readonly ManifestView _ManifestView = new();

            private SnapShotData _Data;
            private int _SelectedTab;

            public void SetData(SnapShotData data)
            {
                _Data = data;
                _ResView.SetData(data);
                _BundleView.SetData(data);
                _ManifestView.SetData(data);
            }

            public void OnGUI(Rect contentRect)
            {
                float headerHeight = EditorGUIUtility.singleLineHeight * 5
                    + EditorGUIUtility.standardVerticalSpacing * 6;
                headerHeight = Math.Min(headerHeight, contentRect.height);

                Rect headerRect = new Rect(contentRect.x, contentRect.y, contentRect.width, headerHeight);
                Rect tableViewRect = new Rect(
                    contentRect.x,
                    headerRect.yMax + EditorGUIUtility.standardVerticalSpacing,
                    contentRect.width,
                    Math.Max(0, contentRect.yMax - headerRect.yMax - EditorGUIUtility.standardVerticalSpacing));

                GUILayout.BeginArea(headerRect);
                DrawControlPanel();
                EditorGUILayout.Space(6);
                DrawSnapshotHeader();
                GUILayout.EndArea();

                DrawSnapshotTable(tableViewRect);
            }

            private void DrawControlPanel()
            {
                using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                {
                    EditorGUILayout.LabelField("Snapshot", EditorStyles.boldLabel);
                    _SelectedTab = GUILayout.Toolbar(
                        _SelectedTab,
                        CTabContents,
                        EditorStyles.toolbarButton,
                        GUILayout.Height(22));
                }
            }

            private void DrawSnapshotHeader()
            {
                if (_Data == null)
                {
                    EditorGUILayout.HelpBox("No snapshot.", MessageType.Info);
                    return;
                }

                using (new EditorGUILayout.HorizontalScope(EditorStyles.helpBox))
                {
                    EditorGUILayout.LabelField("Frame", _Data.FrameIndex.ToString(), GUILayout.Width(100));
                    EditorGUILayout.LabelField("Updated UTC", _Data.FetchTime.ToString("yyyy-MM-dd HH:mm:ss"), GUILayout.Width(190));
                    EditorGUILayout.LabelField("Res", GetCount(_Data.ResItems).ToString(), GUILayout.Width(80));
                    EditorGUILayout.LabelField("Bundle", GetCount(_Data.BundleItems).ToString(), GUILayout.Width(90));
                    EditorGUILayout.LabelField("Manifest", GetManifestCount(_Data.BundleManifest).ToString(), GUILayout.Width(100));
                    GUILayout.FlexibleSpace();
                }

                DrawError(_Data.Error);
            }

            private void DrawSnapshotTable(Rect rect)
            {
                if (_Data == null || rect.height <= 0)
                    return;

                GUILayout.BeginArea(rect);
                switch (_SelectedTab)
                {
                    case 0:
                        _ResView.OnGUI(rect.height);
                        break;
                    case 1:
                        _BundleView.OnGUI(rect.height);
                        break;
                    case 2:
                        _ManifestView.OnGUI(rect.height);
                        break;
                }
                GUILayout.EndArea();
            }

            private static MultiColumnHeader CreateHeader(string[] names, float[] widths)
            {
                MultiColumnHeaderState.Column[] columns =
                    new MultiColumnHeaderState.Column[names.Length];

                for (int i = 0; i < names.Length; i++)
                {
                    columns[i] = new MultiColumnHeaderState.Column
                    {
                        headerContent = new GUIContent(names[i]),
                        headerTextAlignment = TextAlignment.Center,
                        sortedAscending = true,
                        sortingArrowAlignment = TextAlignment.Left,
                        minWidth = 40,
                        width = widths[i],
                        autoResize = false,
                        allowToggleVisibility = false,
                    };
                }

                return new MultiColumnHeader(new MultiColumnHeaderState(columns));
            }

            private static void DrawError(string error)
            {
                if (!string.IsNullOrEmpty(error))
                    EditorGUILayout.HelpBox(error, MessageType.Warning);
            }

            private static int GetCount<T>(List<T> list)
            {
                return list == null ? 0 : list.Count;
            }

            private static int GetManifestCount(BundleManifest manifest)
            {
                return manifest == null || manifest.BundleList == null ? 0 : manifest.BundleList.Length;
            }

            private static bool Contains(string value, string search)
            {
                return !string.IsNullOrEmpty(value)
                    && value.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0;
            }

            private static int CompareString(string value0, string value1)
            {
                return string.Compare(value0 ?? string.Empty, value1 ?? string.Empty, StringComparison.OrdinalIgnoreCase);
            }

            private abstract class SnapshotTableView<T> where T : class, IEdTableViewItem<T>
            {
                private readonly List<T> _Rows = new();
                private readonly EdTableView<T> _Table;
                private bool _Dirty = true;

                protected SnapShotData Data { get; private set; }

                protected SnapshotTableView(string[] names, float[] widths)
                {
                    _Table = new EdTableView<T>(CreateHeader(names, widths));
                }

                public void SetData(SnapShotData data)
                {
                    Data = data;
                    _Dirty = true;
                }

                public void OnGUI(float height)
                {
                    if (_Dirty)
                    {
                        _Dirty = false;
                        _Rows.Clear();
                        if (Data != null)
                            BuildRows(Data, _Rows);
                        _Table.SetData(_Rows);
                    }

                    int count = GetItemCount(Data);
                    if (count <= 0)
                    {
                        EditorGUILayout.HelpBox("Empty.", MessageType.Info);
                        return;
                    }

                    Rect rect = GUILayoutUtility.GetRect(0, height, GUILayout.ExpandWidth(true));
                    _Table.OnGUI(rect);
                }

                protected abstract int GetItemCount(SnapShotData data);

                protected abstract void BuildRows(SnapShotData data, List<T> rows);
            }

            private sealed class ResView : SnapshotTableView<ResRow>
            {
                public ResView() : base(
                    new[] { "Id", "Type", "Users", "Status", "Bundle", "Path" },
                    new[] { 72f, 100f, 58f, 110f, 220f, 360f })
                {
                }

                protected override int GetItemCount(SnapShotData data)
                {
                    return data == null ? 0 : GetCount(data.ResItems);
                }

                protected override void BuildRows(SnapShotData data, List<ResRow> rows)
                {
                    if (data.ResItems == null)
                        return;

                    for (int i = 0; i < data.ResItems.Count; i++)
                        rows.Add(new ResRow(data.ResItems[i]));
                }
            }

            private sealed class BundleView : SnapshotTableView<BundleRow>
            {
                public BundleView() : base(
                    new[] { "Bundle", "Load", "File" },
                    new[] { 360f, 110f, 110f })
                {
                }

                protected override int GetItemCount(SnapShotData data)
                {
                    return data == null ? 0 : GetCount(data.BundleItems);
                }

                protected override void BuildRows(SnapShotData data, List<BundleRow> rows)
                {
                    if (data.BundleItems == null)
                        return;

                    for (int i = 0; i < data.BundleItems.Count; i++)
                        rows.Add(new BundleRow(data.BundleItems[i]));
                }
            }

            private sealed class ManifestView : SnapshotTableView<ManifestRow>
            {
                public ManifestView() : base(
                    new[] { "Bundle", "Deps", "Assets", "Asset Preview" },
                    new[] { 280f, 260f, 64f, 420f })
                {
                }

                protected override int GetItemCount(SnapShotData data)
                {
                    return data == null ? 0 : GetManifestCount(data.BundleManifest);
                }

                protected override void BuildRows(SnapShotData data, List<ManifestRow> rows)
                {
                    BundleManifest manifest = data.BundleManifest;
                    if (manifest == null || manifest.BundleList == null)
                        return;

                    for (int i = 0; i < manifest.BundleList.Length; i++)
                    {
                        BundleManifest.Item item = manifest.BundleList[i];
                        if (item != null)
                            rows.Add(new ManifestRow(manifest, item));
                    }
                }
            }

            private sealed class ResRow : IEdTableViewItem<ResRow>
            {
                private readonly int _Id;
                private readonly string _ResType;
                private readonly int _UserCount;
                private readonly string _Status;
                private readonly string _BundleName;
                private readonly string _Path;
                private readonly string _PathType;

                public ResRow(ResSnapShotItem item)
                {
                    _Id = item.Id;
                    _ResType = item.ResType.ToString();
                    _UserCount = item.UserCount;
                    _Status = item.InstStatus.ToString();
                    _BundleName = item.BundleName ?? string.Empty;
                    _Path = item.Path ?? string.Empty;
                    _PathType = item.PathTypeMask.ToString();
                }

                public bool IsMatch(string search)
                {
                    return Contains(_Id.ToString(), search)
                        || Contains(_ResType, search)
                        || Contains(_UserCount.ToString(), search)
                        || Contains(_Status, search)
                        || Contains(_BundleName, search)
                        || Contains(_Path, search)
                        || Contains(_PathType, search);
                }

                public void OnDrawField(Rect cellRect, int fieldIndex)
                {
                    switch (fieldIndex)
                    {
                        case 0:
                            EditorGUI.LabelField(cellRect, _Id.ToString());
                            break;
                        case 1:
                            EditorGUI.LabelField(cellRect, _ResType);
                            break;
                        case 2:
                            EditorGUI.LabelField(cellRect, _UserCount.ToString());
                            break;
                        case 3:
                            EditorGUI.LabelField(cellRect, _Status);
                            break;
                        case 4:
                            EditorGUI.LabelField(cellRect, _BundleName);
                            break;
                        case 5:
                            EditorGUI.LabelField(cellRect, _Path);
                            break;
                    }
                }

                public int CompareTo(ResRow item, int fieldIndex)
                {
                    switch (fieldIndex)
                    {
                        case 0:
                            return _Id.CompareTo(item._Id);
                        case 1:
                            return CompareString(_ResType, item._ResType);
                        case 2:
                            return _UserCount.CompareTo(item._UserCount);
                        case 3:
                            return CompareString(_Status, item._Status);
                        case 4:
                            return CompareString(_BundleName, item._BundleName);
                        case 5:
                            return CompareString(_Path, item._Path);
                        default:
                            return 0;
                    }
                }
            }

            private sealed class BundleRow : IEdTableViewItem<BundleRow>
            {
                private readonly string _BundleName;
                private readonly string _LoadStatus;
                private readonly string _FileStatus;

                public BundleRow(BundleSnapshotItem item)
                {
                    _BundleName = item.BundleName ?? string.Empty;
                    _LoadStatus = item.BundleStatus.ToString();
                    _FileStatus = item.FileStatus.ToString();
                }

                public bool IsMatch(string search)
                {
                    return Contains(_BundleName, search)
                        || Contains(_LoadStatus, search)
                        || Contains(_FileStatus, search);
                }

                public void OnDrawField(Rect cellRect, int fieldIndex)
                {
                    switch (fieldIndex)
                    {
                        case 0:
                            EditorGUI.LabelField(cellRect, _BundleName);
                            break;
                        case 1:
                            EditorGUI.LabelField(cellRect, _LoadStatus);
                            break;
                        case 2:
                            EditorGUI.LabelField(cellRect, _FileStatus);
                            break;
                    }
                }

                public int CompareTo(BundleRow item, int fieldIndex)
                {
                    switch (fieldIndex)
                    {
                        case 0:
                            return CompareString(_BundleName, item._BundleName);
                        case 1:
                            return CompareString(_LoadStatus, item._LoadStatus);
                        case 2:
                            return CompareString(_FileStatus, item._FileStatus);
                        default:
                            return 0;
                    }
                }
            }

            private sealed class ManifestRow : IEdTableViewItem<ManifestRow>
            {
                private readonly string _BundleName;
                private readonly string _Deps;
                private readonly int _AssetCount;
                private readonly string _AssetPreview;
                private readonly string _AllAssets;

                public ManifestRow(BundleManifest manifest, BundleManifest.Item item)
                {
                    _BundleName = item.Name ?? string.Empty;
                    _Deps = GetDepsText(manifest, item.Deps);

                    string[] assets = item.GetAssets();
                    _AssetCount = assets.Length;
                    _AllAssets = string.Join(", ", assets);
                    _AssetPreview = GetAssetPreview(assets);
                }

                public bool IsMatch(string search)
                {
                    return Contains(_BundleName, search)
                        || Contains(_Deps, search)
                        || Contains(_AllAssets, search);
                }

                public void OnDrawField(Rect cellRect, int fieldIndex)
                {
                    switch (fieldIndex)
                    {
                        case 0:
                            EditorGUI.LabelField(cellRect, _BundleName);
                            break;
                        case 1:
                            EditorGUI.LabelField(cellRect, _Deps);
                            break;
                        case 2:
                            EditorGUI.LabelField(cellRect, _AssetCount.ToString());
                            break;
                        case 3:
                            EditorGUI.LabelField(cellRect, _AssetPreview);
                            break;
                    }
                }

                public int CompareTo(ManifestRow item, int fieldIndex)
                {
                    switch (fieldIndex)
                    {
                        case 0:
                            return CompareString(_BundleName, item._BundleName);
                        case 1:
                            return CompareString(_Deps, item._Deps);
                        case 2:
                            return _AssetCount.CompareTo(item._AssetCount);
                        case 3:
                            return CompareString(_AssetPreview, item._AssetPreview);
                        default:
                            return 0;
                    }
                }

                private static string GetDepsText(BundleManifest manifest, int[] deps)
                {
                    if (deps == null || deps.Length == 0)
                        return string.Empty;

                    string[] names = new string[deps.Length];
                    for (int i = 0; i < deps.Length; i++)
                    {
                        int index = deps[i];
                        if (manifest.BundleList != null
                            && index >= 0
                            && index < manifest.BundleList.Length
                            && manifest.BundleList[index] != null)
                        {
                            names[i] = manifest.BundleList[index].Name ?? index.ToString();
                        }
                        else
                        {
                            names[i] = index.ToString();
                        }
                    }

                    return string.Join(", ", names);
                }

                private static string GetAssetPreview(string[] assets)
                {
                    if (assets == null || assets.Length == 0)
                        return string.Empty;

                    const int maxCount = 3;
                    int count = Math.Min(assets.Length, maxCount);
                    string value = string.Join(", ", assets, 0, count);
                    if (assets.Length > maxCount)
                        value += " ...";
                    return value;
                }
            }
        }
    }
}
