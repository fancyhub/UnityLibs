/*************************************************************************************
 * Author  : cunyu.fan
 * Title   : AssetDatabase dependency cache
 * Desc    : 独立的 Editor 依赖缓存工具，不参与打包流程。
*************************************************************************************/

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;

namespace FH.AssetBundleBuilder.Ed
{
    /// <summary>
    /// AssetDatabase.GetDependencies 的持久化缓存。
    /// 这里只缓存 Unity 返回的直接依赖，不额外过滤资源。
    /// </summary>
    public sealed class UnityDependencyCache : IBuildStepCallback
    {
        // v2: 依赖存 GUID，读时通过 GUIDToAssetPath 还原当前路径，文件移动不破缓存。
        private const int CacheVersion = 2;
        private const string DefaultCachePath =
            "Library/FancyHub/AssetBundleBuilder/asset_dependency_cache.bytes";

        private sealed class Record
        {
            public string DependencyHash;
            public string[] DependencyGuids;
        }

        private readonly string _cachePath;
        private readonly Dictionary<string, Record> _records =
            new Dictionary<string, Record>(StringComparer.Ordinal);
        private bool _dirty;

        private UnityDependencyCache(string cachePath)
        {
            _cachePath = Path.GetFullPath(cachePath.Replace('/', Path.DirectorySeparatorChar));
        }

        /// <summary>
        /// 创建依赖缓存。
        /// 依赖会在 GetDependencies 调用时按需搜集。
        /// </summary>
        public static UnityDependencyCache Create(string cachePath = DefaultCachePath)
        {
            var cache = new UnityDependencyCache(cachePath);
            cache.Load();
            return cache;
        }

        /// <summary>
        /// 保存缓存。
        /// </summary>
        public void Save()
        {
            if (!_dirty)
                return;

            var directory = Path.GetDirectoryName(_cachePath);
            if (!string.IsNullOrEmpty(directory))
                Directory.CreateDirectory(directory);

            var tempPath = _cachePath + ".tmp";
            try
            {
                using (var stream = File.Create(tempPath))
                using (var writer = new BinaryWriter(stream))
                {
                    writer.Write(CacheVersion);
                    writer.Write(_records.Count);

                    foreach (var pair in _records.OrderBy(pair => pair.Key, StringComparer.Ordinal))
                    {
                        writer.Write(pair.Key);
                        writer.Write(pair.Value.DependencyHash ?? string.Empty);

                        var guids = pair.Value.DependencyGuids ?? Array.Empty<string>();
                        writer.Write(guids.Length);
                        foreach (var guid in guids)
                            writer.Write(guid ?? string.Empty);
                    }
                }

                if (File.Exists(_cachePath))
                    File.Delete(_cachePath);
                File.Move(tempPath, _cachePath);
                _dirty = false;
            }
            finally
            {
                if (File.Exists(tempPath))
                    File.Delete(tempPath);
            }
        }

        /// <summary>
        /// 获取资源依赖。
        /// 首次查询或依赖 Hash 发生变化时，调用 Unity 获取依赖并更新内存缓存。
        /// </summary>
        public string[] GetDependencies(string assetPath)
        {
            assetPath = NormalizeAssetPath(assetPath);
            if (string.IsNullOrEmpty(assetPath))
                return Array.Empty<string>();

            var dependencyHash = AssetDatabase.GetAssetDependencyHash(assetPath).ToString();
            if (_records.TryGetValue(assetPath, out var record)
                && string.Equals(record.DependencyHash, dependencyHash, StringComparison.Ordinal))
            {
                return ResolveGuidsToPaths(record.DependencyGuids);
            }

            string[] currentPaths = AssetDatabase.GetDependencies(assetPath, false);
            string[] currentGuids = ConvertPathsToGuids(currentPaths);

            record = new Record
            {
                DependencyHash = dependencyHash,
                DependencyGuids = currentGuids,
            };
            _records[assetPath] = record;
            _dirty = true;
            return currentPaths.Select(NormalizeAssetPath).ToArray();
        }

        private void Load()
        {
            if (!File.Exists(_cachePath))
                return;

            try
            {
                using (var stream = File.OpenRead(_cachePath))
                using (var reader = new BinaryReader(stream))
                {
                    int version = reader.ReadInt32();
                    if (version != CacheVersion && version != 1)
                        return;
                    bool isV1 = (version == 1);

                    var count = reader.ReadInt32();
                    for (var i = 0; i < count; i++)
                    {
                        var path = NormalizeAssetPath(reader.ReadString());
                        var record = new Record
                        {
                            DependencyHash = reader.ReadString(),
                        };

                        int depCount = reader.ReadInt32();
                        var entries = new string[depCount];
                        for (var j = 0; j < depCount; j++)
                            entries[j] = reader.ReadString();

                        if (isV1)
                        {
                            // v1 旧格式存的是路径，升级为 GUID；清空 hash 强制下次 miss 重查
                            record.DependencyGuids = ConvertPathsToGuids(entries);
                            record.DependencyHash = string.Empty;
                            _dirty = true;
                        }
                        else
                        {
                            record.DependencyGuids = entries;
                        }

                        _records[path] = record;
                    }
                }
                // v1 升级后保持 _dirty = true，确保升级结果写入磁盘
            }
            catch (Exception exception)
            {
                _records.Clear();
                UnityEngine.Debug.LogWarning(
                    $"Load asset dependency cache failed: {_cachePath}\n{exception.Message}");
            }
        }

        private static string NormalizeAssetPath(string path)
        {
            return string.IsNullOrEmpty(path) ? string.Empty : path.Replace('\\', '/');
        }

        private static string[] ConvertPathsToGuids(string[] paths)
        {
            if (paths == null || paths.Length == 0)
                return Array.Empty<string>();

            var result = new string[paths.Length];
            for (int i = 0; i < paths.Length; i++)
            {
                string path = NormalizeAssetPath(paths[i]);
                string guid = AssetDatabase.AssetPathToGUID(path);
                result[i] = string.IsNullOrEmpty(guid) ? path : guid;
            }
            return result;
        }

        private static string[] ResolveGuidsToPaths(string[] guids)
        {
            if (guids == null || guids.Length == 0)
                return Array.Empty<string>();

            var result = new string[guids.Length];
            for (int i = 0; i < guids.Length; i++)
            {
                string entry = guids[i];
                if (string.IsNullOrEmpty(entry))
                {
                    result[i] = string.Empty;
                    continue;
                }

                if (entry.Length == 32 && IsHexString(entry))
                {
                    string path = AssetDatabase.GUIDToAssetPath(entry);
                    result[i] = string.IsNullOrEmpty(path) ? entry : NormalizeAssetPath(path);
                }
                else
                {
                    result[i] = entry;
                }
            }
            return result;
        }

        private static bool IsHexString(string s)
        {
            foreach (char c in s)
            {
                if (!((c >= '0' && c <= '9') || (c >= 'a' && c <= 'f') || (c >= 'A' && c <= 'F')))
                    return false;
            }
            return true;
        }

        public void OnBuildStep(EBuildStep step, ABBuildContext context)
        {
            Save();
        }
    }
}
