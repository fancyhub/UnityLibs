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

            context.UserData.Set(BuildContextUserDataDefine.SbpBuildResult, buildResults);

            foreach (var p in context.AssetGraph.Bundles)
            {
                string path = System.IO.Path.Combine(context.OutputDir, p.Name);
                if (System.IO.File.Exists(path))
                {
                    p.FileHash = FileUtil.CalcFileHash(path);
                }
            }

        }
    }


    public partial class AssetGraph
    {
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
