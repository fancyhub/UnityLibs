/*************************************************************************************
 * Author  : cunyu.fan
 * Time    : 2021/5/17
 * Title   : 
 * Desc    : 
*************************************************************************************/

using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.Build.Content;

#if ENABLE_SBP
using UnityEditor.Build.Pipeline;
using UnityEditor.Build.Pipeline.Injector;
using UnityEditor.Build.Pipeline.Interfaces;
#endif

namespace FH.AssetBundleBuilder.Ed
{
    public partial class BundleBuilderSbpSimple : IBundleBuilder
    {
        private BuilderParam _param;
        public BundleBuilderSbpSimple(BuilderParam par)
        {
            _param = par;
        }
    }

#if !ENABLE_SBP
    public class partial BundleBuilderSbpSimple : IBundleBuilder
    {
        public void Build(ABBuildContext context)
        {
            throw new NotImplementedException();
        }
    }
#else

    public partial class BundleBuilderSbpSimple : IBundleBuilder
    {
        public void Build(ABBuildContext context)
        {
            var sbp_tasks = UnityEditor.Build.Pipeline.DefaultBuildTasks.Create(UnityEditor.Build.Pipeline.DefaultBuildTasks.Preset.AssetBundleCompatible);


            var sbp_content = context.AssetGraph.GenBundleBuildContent_SbpSimple();

            var sbp_param = _param.SBPParam.ToSbpParam(context.Target, context.OutputDir);

            UnityEditor.Build.Pipeline.Utilities.ScriptableBuildPipeline.slimWriteResults = false;
            var exitCode = UnityEditor.Build.Pipeline.ContentPipeline.BuildAssetBundles(
                sbp_param,
                sbp_content,
                out IBundleBuildResults buildResults,
                sbp_tasks);

            if (exitCode != UnityEditor.Build.Pipeline.ReturnCode.Success)
                throw new UnityEditor.Build.BuildFailedException("SBP Build Error: " + exitCode);

            var build_result = CreateAssetSizeDictFromBuildResult(buildResults);
            context.UserData.Set(BuildContextUserDataDefine.FileSizeFromBuildResult, buildResults);

            foreach (var p in context.AssetGraph.Bundles)
            {
                string path = System.IO.Path.Combine(context.OutputDir, p.Name);
                if (System.IO.File.Exists(path))
                {
                    p.FileHash = FileUtil.CalcFileHash(path);
                }
            }
            context.AssetGraph.UpdateAssetSizeFromBuildResult(build_result);

        }

        public static Dictionary<string, long> CreateAssetSizeDictFromBuildResult(UnityEditor.Build.Pipeline.Interfaces.IBundleBuildResults result)
        {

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
        }
    }


    public partial class AssetGraph
    {
        internal void UpdateAssetSizeFromBuildResult(Dictionary<string, long> asset_size)
        {
            foreach (var p in Assets)
            {
                if (asset_size.TryGetValue(p.GUID, out var size))
                    p.FileSize = size;
            }
        }

        internal UnityEditor.Build.Pipeline.Interfaces.IBundleBuildContent GenBundleBuildContent_SbpSimple()
        {
            if (Bundles.Count == 0)
            {
                throw new System.Exception("没有任何资源被打包");
            }

            List<UnityEditor.AssetBundleBuild> builder_list = new List<UnityEditor.AssetBundleBuild>(Bundles.Count);
            foreach (Bundle node in Bundles)
            {
                UnityEditor.AssetBundleBuild builder = GenAssetBundleBuild_SbpSimple(node);

                if (builder.assetBundleName == null || builder.assetNames.Length == 0)
                {
                    throw new Exception("有node 为空 " + node.Name);
                    //continue;
                }
                builder_list.Add(builder);
            }
            return new UnityEditor.Build.Pipeline.BundleBuildContent(builder_list.ToArray());
        }

        internal UnityEditor.AssetBundleBuild GenAssetBundleBuild_SbpSimple(Bundle bundle)
        {
            List<Asset> asset_list = new List<Asset>();
            GetAssetList(bundle.Assets, asset_list);

            UnityEditor.AssetBundleBuild ret = new UnityEditor.AssetBundleBuild();
            ret.assetBundleName = bundle.Name;
            ret.assetNames = _GetAssetPathList(asset_list);
            ret.addressableNames = _GetAllAddressNames_SbpSimple(asset_list);
            return ret;
        }

        private static string[] _GetAllAddressNames_SbpSimple(List<Asset> asset_list)
        {
            string[] ret = new string[asset_list.Count];
            for (int i = 0; i < asset_list.Count; i++)
            {
                var asset = asset_list[i];
                if (asset.Export)
                    ret[i] = asset.Address;
                else
                {
                    ret[i] = asset.GUID;
                    //ret[i] = CIgnoreAddressName;
                }
            }
            return ret;
        }
    }


    public partial class BuilderParam
    {
        public partial class SBPParamConfig
        {
            public UnityEditor.Build.Pipeline.BundleBuildParameters ToSbpParam(BuildTarget target, string output_dir)
            {
                var target_group = UnityEditor.BuildPipeline.GetBuildTargetGroup(target);
                var ret = new UnityEditor.Build.Pipeline.BundleBuildParameters(target, target_group, output_dir);

                switch (Compression)
                {
                    default:
                        ret.BundleCompression = UnityEngine.BuildCompression.Uncompressed;
                        break;

                    case UnityEngine.CompressionType.Lzma:
                        ret.BundleCompression = UnityEngine.BuildCompression.LZMA;
                        break;
                    case UnityEngine.CompressionType.Lz4:
                    case UnityEngine.CompressionType.Lz4HC:
                        ret.BundleCompression = UnityEngine.BuildCompression.LZ4;
                        break;
                }
                ret.ContentBuildFlags = BuildFlags;
                ret.UseCache = UseCache;
                ret.CacheServerHost = CacheServerHost;
                ret.CacheServerPort = CacheServerPort;
                ret.WriteLinkXML = WriteLinkXML;
                ret.ScriptOptions = ScriptOptions;
                ret.AppendHash = false;

                return ret;
            }
        }
    }

#endif
}
