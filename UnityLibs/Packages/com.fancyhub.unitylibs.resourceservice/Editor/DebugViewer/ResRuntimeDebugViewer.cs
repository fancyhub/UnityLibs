
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEditor;
using UnityEngine;


namespace FH
{
    public sealed partial class ResRuntimeDebugViewer : EditorWindow
    {
        private BundleManifest _LastManifest;

        public class SnapShotData
        {
            public int FrameIndex;
            public string Error;
            public List<ResSnapShotItem> ResItems;
            public List<BundleSnapshotItem> BundleItems;
            public BundleManifest BundleManifest;
            public DateTime FetchTime;
        }

        private List<SnapShotData> _HistoryData = new List<SnapShotData>();

        private ResRuntimeSnapshot _SnapshotView;
        private bool _IncludeBundleManifest;
        private int _HistoryIndex = -1;
        private const float CToolbarHeight = 22;
        private const float CHistoryHeight = 58;
        private const float CHistoryItemWidth = 112;
        private const float CHistoryItemSpacing = 4;
        private const float CHistoryScrollbarHeight = 10;
        private static GUIStyle _HistoryButtonStyle;
        private Vector2 _HistoryScroll;
        private bool _ScrollHistoryToLatest;

        [MenuItem("Tools/FancyHub/Res/Res Runtime Debug Viewer")]
        public static void Open()
        {
            ResRuntimeDebugViewer window = GetWindow<ResRuntimeDebugViewer>();
            window.titleContent = new GUIContent("Res Service Debug");
            window.minSize = new Vector2(760, 420);
            window.Show();
        }

        private void OnEnable()
        {
            DebugConnectionClient.Register(ResService.DebugKeyPlayer2Editor, OnPlayerMessage);
            DebugConnectionClient.Connected += OnConnectionChanged;
            DebugConnectionClient.Disconnected += OnConnectionChanged;
            _SnapshotView = new ResRuntimeSnapshot();
            _IncludeBundleManifest = true;
            _LastManifest = null;
            _HistoryIndex = _HistoryData.Count - 1;
        }

        private void OnDisable()
        {
            _SnapshotView = null;
            DebugConnectionClient.Unregister(ResService.DebugKeyPlayer2Editor, OnPlayerMessage);
            DebugConnectionClient.Connected -= OnConnectionChanged;
            DebugConnectionClient.Disconnected -= OnConnectionChanged;
        }

        private void OnGUI()
        {
            Rect toolbarRect = new Rect(0, 0, position.width, CToolbarHeight);
            GUILayout.BeginArea(toolbarRect);
            DrawToolbar();
            GUILayout.EndArea();

            Rect historyRect = new Rect(
                0,
                toolbarRect.yMax,
                position.width,
                CHistoryHeight);
            DrawHistory(historyRect);

            float contentY = historyRect.yMax + EditorGUIUtility.standardVerticalSpacing;
            Rect contentRect = new Rect(
                0,
                contentY,
                position.width,
                Math.Max(0, position.height - contentY));
            _SnapshotView?.OnGUI(contentRect);
        }

        private void DrawToolbar()
        {
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                DebugConnectionWindow.DrawOnToolBar(Repaint);
                GUILayout.Space(6);

                if (GUILayout.Button("Snap", EditorStyles.toolbarButton, GUILayout.Width(72)))
                    RequestSnapShot();

                if (GUILayout.Button("Clear", EditorStyles.toolbarButton, GUILayout.Width(72)))
                    Clear();

                using (new EditorGUI.DisabledScope(_HistoryData.Count == 0))
                {
                    if (GUILayout.Button("Export", EditorStyles.toolbarButton, GUILayout.Width(72)))
                        ExportHistory();
                }

                GUILayout.FlexibleSpace();
            }
        }

        private void DrawHistory(Rect rect)
        {
            GUI.Box(rect, GUIContent.none, EditorStyles.toolbar);

            if (_HistoryData.Count == 0)
            {
                GUI.Label(
                    new Rect(rect.x + 6, rect.y, rect.width - 12, rect.height),
                    "History: Empty",
                    EditorStyles.miniLabel);
                return;
            }

            float contentWidth = _HistoryData.Count * (CHistoryItemWidth + CHistoryItemSpacing) + CHistoryItemSpacing;
            Rect itemAreaRect = new Rect(
                rect.x,
                rect.y + 4,
                rect.width,
                rect.height - CHistoryScrollbarHeight - 6);
            Rect scrollbarRect = new Rect(
                rect.x,
                itemAreaRect.yMax,
                rect.width,
                CHistoryScrollbarHeight);

            float maxScroll = Math.Max(0, contentWidth - itemAreaRect.width);
            _HistoryScroll.x = Mathf.Clamp(_HistoryScroll.x, 0, maxScroll);
            Rect clipRect = new Rect(
                itemAreaRect.x,
                itemAreaRect.y,
                itemAreaRect.width,
                itemAreaRect.height);

            GUI.BeginClip(clipRect);
            for (int i = 0; i < _HistoryData.Count; i++)
            {
                Rect itemRect = new Rect(
                    CHistoryItemSpacing + i * (CHistoryItemWidth + CHistoryItemSpacing) - _HistoryScroll.x,
                    0,
                    CHistoryItemWidth,
                    clipRect.height);
                SnapShotData data = _HistoryData[i];
                string label = "#" + data.FrameIndex + "\n" + data.FetchTime.ToString("HH:mm:ss");
                if (GUI.Button(itemRect, label, GetHistoryButtonStyle()))
                    SelectHistory(i);

                if (i == _HistoryIndex)
                {
                    EditorGUI.DrawRect(
                        new Rect(itemRect.x + 2, itemRect.y + 3, 2, itemRect.height - 6),
                        new Color(0.25f, 0.65f, 1f));
                }
            }

            GUI.EndClip();

            _HistoryScroll.x = GUI.HorizontalScrollbar(
                scrollbarRect,
                _HistoryScroll.x,
                itemAreaRect.width,
                0,
                contentWidth);

            if (_ScrollHistoryToLatest)
            {
                _ScrollHistoryToLatest = false;
                float selectedX = _HistoryIndex * (CHistoryItemWidth + CHistoryItemSpacing);
                _HistoryScroll.x = Mathf.Clamp(
                    selectedX,
                    0,
                    maxScroll);
            }
        }

        private static GUIStyle GetHistoryButtonStyle()
        {
            if (_HistoryButtonStyle == null)
            {
                _HistoryButtonStyle = new GUIStyle(GUI.skin.button)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontSize = EditorStyles.miniLabel.fontSize,
                    fixedHeight = 0,
                    padding = new RectOffset(4, 4, 2, 2),
                    wordWrap = false,
                };
            }

            return _HistoryButtonStyle;
        }

        private void ExportHistory()
        {
            string parentDirectory = EditorUtility.SaveFolderPanel("Export Snapshot History", "", "");
            if (string.IsNullOrEmpty(parentDirectory))
                return;

            string directory = Path.Combine(parentDirectory,
                "ResRuntimeHistory_" + DateTime.Now.ToString("yyyyMMdd_HHmmss", CultureInfo.InvariantCulture)
                + "_" + Guid.NewGuid().ToString("N"));
            try
            {
                Directory.CreateDirectory(directory);
                WriteHistory(directory);
                EditorUtility.DisplayDialog("Export Snapshot History", "Exported to:\n" + directory, "OK");
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                EditorUtility.DisplayDialog("Export Failed", e.Message + "\n\nDirectory: " + directory, "OK");
            }
        }

        private void WriteHistory(string directory)
        {
            var manifests = new Dictionary<BundleManifest, string>();
            using (var history = new CsvWriter(Path.Combine(directory, "history.csv"), true))
            using (var resources = new CsvWriter(Path.Combine(directory, "res.csv"), true))
            using (var bundles = new CsvWriter(Path.Combine(directory, "bundle.csv"), true))
            {
                WriteCsvRow(history, "HistoryIndex", "FrameIndex", "FetchTimeUtc", "Error", "ManifestFile");
                WriteCsvRow(resources, "HistoryIndex", "FrameIndex", "Id", "ResType", "Path", "UpgradeFlag",
                    "PathTypeMask", "UserCount", "Users", "InstStatus", "BundleName");
                WriteCsvRow(bundles, "HistoryIndex", "FrameIndex", "BundleName", "BundleStatus", "FileStatus");

                for (int i = 0; i < _HistoryData.Count; i++)
                {
                    SnapShotData data = _HistoryData[i];
                    string historyIndex = (i + 1).ToString(CultureInfo.InvariantCulture);
                    string frameIndex = data.FrameIndex.ToString(CultureInfo.InvariantCulture);
                    string manifestFile = string.Empty;
                    if (data.BundleManifest != null && !manifests.TryGetValue(data.BundleManifest, out manifestFile))
                    {
                        manifestFile = "manifest_" + (manifests.Count + 1).ToString("D3", CultureInfo.InvariantCulture) + ".json";
                        File.WriteAllText(Path.Combine(directory, manifestFile), JsonUtility.ToJson(data.BundleManifest, true));
                        manifests.Add(data.BundleManifest, manifestFile);
                    }

                    WriteCsvRow(history, historyIndex, frameIndex,
                        data.FetchTime.ToString("O", CultureInfo.InvariantCulture), data.Error, manifestFile);

                    if (data.ResItems != null)
                    {
                        foreach (ResSnapShotItem item in data.ResItems)
                        {
                            WriteCsvRow(resources, historyIndex, frameIndex,
                                item.Id.ToString(CultureInfo.InvariantCulture), item.ResType.ToString(), item.Path,
                                item.UpgradeFlag.ToString(), item.PathTypeMask.Value.ToString(CultureInfo.InvariantCulture),
                                item.UserCount.ToString(CultureInfo.InvariantCulture),
                                item.Users == null ? null : string.Join(" | ", item.Users),
                                item.InstStatus.ToString(), item.BundleName);
                        }
                    }

                    if (data.BundleItems != null)
                    {
                        foreach (BundleSnapshotItem item in data.BundleItems)
                        {
                            WriteCsvRow(bundles, historyIndex, frameIndex, item.BundleName,
                                item.BundleStatus.ToString(), item.FileStatus.ToString());
                        }
                    }
                }
            }
        }

        private static void WriteCsvRow(CsvWriter writer, params string[] values)
        {
            writer.WriteWords(values);
            writer.NextRow();
        }

        private void Clear()
        {
            _LastManifest = null;
            _IncludeBundleManifest = true;
            _HistoryData.Clear();
            _HistoryIndex = -1;
        }

        private void RequestSnapShot()
        {
            if (DebugConnectionClient.IsConnected)
            {
                SnapShotRequest request = new SnapShotRequest
                {
                    IncludeBundleManifest = _IncludeBundleManifest,
                };

                DebugConnectionClient.Send(ResService.DebugKeyEditor2Player, request.Serialize2Bytes());
            }
            else
            {
                var data = ResService.SnapShotData(_IncludeBundleManifest);
                OnDataRecv(data);
            }
        }

        private void OnDataRecv(SnapShot origData)
        {
            SnapShotData data = new SnapShotData();
            data.FrameIndex = origData.FrameIndex;
            data.BundleItems = origData.BundleItems;
            data.ResItems = origData.ResItems;
            data.BundleManifest = origData.BundleManifest;
            data.FetchTime = DateTime.UtcNow;
            data.Error = origData.Error;

            if (data.BundleManifest != null)
            {
                _LastManifest = data.BundleManifest;
                _IncludeBundleManifest = false;
            }
            else
            {
                data.BundleManifest = _LastManifest;
            }

            _HistoryData.Add(data);
            SelectHistory(_HistoryData.Count - 1);
            _ScrollHistoryToLatest = true;
            Repaint();
        }

        private void OnPlayerMessage(DebugConnectionMessageEventArgs msg)
        {
            try
            {
                var origData = SnapShot.DeserializeFromBytes(msg.Data);
                OnDataRecv(origData);
            }
            catch (Exception e)
            {
                SnapShotData data = new SnapShotData();
                data.FrameIndex = -1;
                data.FetchTime = DateTime.UtcNow;
                data.Error = e.Message;
                data.BundleManifest = _LastManifest;
                _HistoryData.Add(data);
                SelectHistory(_HistoryData.Count - 1);
                _ScrollHistoryToLatest = true;
                Debug.LogException(e);
                Repaint();
            }

        }

        private void OnConnectionChanged()
        {
            _IncludeBundleManifest = true;
            _LastManifest = null;
        }

        private void SelectHistory(int index)
        {
            if (_HistoryData.Count == 0)
            {
                _HistoryIndex = -1;
                _SnapshotView.SetData(null);
                return;
            }

            _HistoryIndex = Mathf.Clamp(index, 0, _HistoryData.Count - 1);
            _SnapshotView.SetData(_HistoryData[_HistoryIndex]);
        }
    }
}
