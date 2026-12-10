/*************************************************************************************
 * Author  : cunyu.fan
 * Time    : 2023/12/14
 * Title   : 
 * Desc    : 
*************************************************************************************/

using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace FH.AssetBundleBuilder.Ed
{
    public sealed class UnityAssetFileSizeCache : IBuildStepCallback
    {
        private const int CacheVersion = 1;

        private const string DefaultCachePath = "Library/FancyHub/AssetBundleBuilder/asset_size_cache.bytes";
        private readonly string _cachePath;

        private readonly Dictionary<string, long> _records = new Dictionary<string, long>();
        private bool _dirty;

        private UnityAssetFileSizeCache(string cachePath)
        {
            _cachePath = Path.GetFullPath(cachePath.Replace('/', Path.DirectorySeparatorChar));
            _dirty = false;
        }

        public static UnityAssetFileSizeCache Create(string cachePath = DefaultCachePath)
        {
            var ret = new UnityAssetFileSizeCache(cachePath);
            ret.Load();
            return ret;
        }

        public long GetFileSize(string asset_path, string guid, EAssetFileType asset_type)
        {
            if (_records.TryGetValue(guid, out var fileSize))
                return fileSize;

            if (!UnityAssetSizeCalculator.Calc(asset_path, asset_type, out fileSize))
                return 0;

            _records[guid] = fileSize;
            _dirty = true;
            return fileSize;
        }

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

                    foreach (var pair in _records)
                    {
                        writer.Write(pair.Key);
                        writer.Write(pair.Value);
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

        public void OnBuildStep(EBuildStep step, ABBuildContext context)
        {
            if (step == EBuildStep.UnityBuildBundles)
            {
                var build_result = context.UserData.Get(BuildContextUserDataDefine.SbpBuildResult);
                var dict = _CreateSizeFromSbpBuildResult(build_result);
                if (dict != null)
                {                    
                    foreach (var p in dict)
                    {
                        _records[p.Key] = p.Value;
                    }
                    _dirty = true;
                }
            }
            Save();
        }

        private void Load()
        {
            _dirty = false;
            _records.Clear();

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
                    _records.EnsureCapacity(count);

                    for (var i = 0; i < count; i++)
                    {
                        var guid = reader.ReadString();
                        var size = reader.ReadInt64();
                        _records[guid] = size;
                    }
                }
                // v1 升级后保持 _dirty = true，确保升级结果写入磁盘
            }
            catch (Exception exception)
            {
                _records.Clear();
                UnityEngine.Debug.LogWarning(
                    $"Load asset size cache failed: {_cachePath}\n{exception.Message}");
            }
        }
               

        private static Dictionary<string, long> _CreateSizeFromSbpBuildResult(object build_result_obj)
        {
#if ENABLE_SBP
            if (build_result_obj is not UnityEditor.Build.Pipeline.Interfaces.IBundleBuildResults result)
                return null;

            var sizes = new Dictionary<UnityEditor.Build.Content.ObjectIdentifier, long>();
            var duplicates = new HashSet<UnityEditor.Build.Content.ObjectIdentifier>();

            foreach (var writeResult in result.WriteResults.Values)
            {
                foreach (var obj in writeResult.serializedObjects)
                {
                    long size = checked((long)obj.header.size + (long)obj.rawData.size);
                    if (!sizes.TryAdd(obj.serializedObject, size))
                        duplicates.Add(obj.serializedObject);
                }
            }

            var records = new Dictionary<string, long>();
            foreach (var asset in result.AssetResults)
            {
                var objects = asset.Value.IncludedObjects;
                if (objects == null || objects.Count == 0)
                    continue;

                long total = 0;
                bool complete = true;
                var visited = new HashSet<UnityEditor.Build.Content.ObjectIdentifier>();

                foreach (var obj in objects)
                {
                    if (!visited.Add(obj))
                        continue;

                    if (duplicates.Contains(obj) || !sizes.TryGetValue(obj, out var size))
                    {
                        complete = false;
                        break;
                    }

                    total = checked(total + size);
                }

                if (complete && total > 0)
                    records[asset.Key.ToString()] = total;
            }

            return records.Count > 0 ? records : null;
#else
    return null;
#endif
        }

        private static class UnityAssetSizeCalculator
        {
            private static readonly Dictionary<string, float> CompressFactory = new() {
                {".prefab",    1/8.0f},
                {".fbx",       1/1.8f},
                {".tga",       1/2.0f},
                {".mat",       1/6.0f},
                {".anim",      1/6.2f},
                {".png",       1/2.4f},
                {".jpg",       1/2.8f},
                {".jpeg",      1/2.8f},
                {".playable",  1/2.5f},
            };

            private const float DefaultCompressFactory = 1 / 3.0f;

            public static bool Calc(string asset_path, EAssetFileType file_type, out long size)
            {
                size = 0;
                switch (file_type)
                {
                    case EAssetFileType.shader:
                    case EAssetFileType.shadergraph:
                    case EAssetFileType.shader_var_collection:
                        return true;

                    case EAssetFileType.texture:
                        if (_CaclTextureSize(asset_path, out size))
                            return true;
                        break;
                }

                return _CalcNormalFileInfoSize(asset_path, out size);
            }

            private static bool _CalcNormalFileInfoSize(string asset_path, out long size)
            {
                try
                {
                    var info = new FileInfo(asset_path);
                    size = info.Length;

                    string ext = System.IO.Path.GetExtension(asset_path).ToLower();
                    float factory = DefaultCompressFactory;
                    if (CompressFactory.TryGetValue(ext, out var v))
                        factory = v;
                    size = (long)(size * factory);
                    return true;
                }
                catch (Exception ex)
                {
                    BuilderLog.Error(ex);
                    size = 0;
                    return false;
                }
            }

            private static bool _CaclTextureSize(string asset_path, out long size)
            {
                size = 0;
                var texture = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Texture2D>(asset_path);
                if (texture == null)
                    return false;

                size = (long)(texture.width * texture.height * GetTexturePixelSize(texture.format));
                Resources.UnloadAsset(texture);
                return true;
            }


            private static float GetTexturePixelSize(TextureFormat format)
            {
                return format switch
                {
                    TextureFormat.RGBA64 => 8f,
                    TextureFormat.RGBA32 => 4f,
                    TextureFormat.RGB24 => 3f,
                    TextureFormat.ARGB32 => 4f,
                    TextureFormat.RGBAHalf => 1f,
                    TextureFormat.RGB565 => 2.25f,
                    TextureFormat.RGBAFloat => 2f,
                    TextureFormat.RGB9e5Float => 4f,
                    TextureFormat.Alpha8 => 1f,
                    TextureFormat.ETC2_RGBA8 => 1f,
                    TextureFormat.ETC2_RGB => 0.5f,
                    TextureFormat.DXT1 => 0.5f,
                    TextureFormat.DXT5 => 1f,
                    TextureFormat.ASTC_4x4 => 1f,
                    TextureFormat.ASTC_6x6 => 0.444f,
                    TextureFormat.ASTC_8x8 => 0.25f,
                    TextureFormat.BC4 => 0.4f,
                    TextureFormat.BC5 => 0.5f,
                    TextureFormat.BC7 => 1f,
                    TextureFormat.PVRTC_RGBA4 => 0.5f,
                    TextureFormat.PVRTC_RGB4 => 0.25f,
                    TextureFormat.DXT1Crunched => 0.5f,
                    TextureFormat.DXT5Crunched => 1f,
                    _ => 1f
                };
            }
        }
    }
}
