/*************************************************************************************
 * Author  : cunyu.fan
 * Time    : 2023/12/12
 * Title   : 
 * Desc    : 
*************************************************************************************/

using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;

namespace FH.AssetBundleBuilder.Ed
{
    public class BundleBuilderLegacy : IBundleBuilder
    {
        private BuilderParam _param;
        public BundleBuilderLegacy(BuilderParam par)
        {
            _param = par;
        }

        public void Build(ABBuildContext context)
        {
            var buildInfoList = context.AssetGraph.GenAssetBundleBuildList_Legacy();
            var unityManifest = UnityEditor.BuildPipeline.BuildAssetBundles(context.OutputDir, buildInfoList, _param.BuildOptions, context.Target);

            foreach (var p in context.AssetGraph.Bundles)
            {
                p.FileHash = unityManifest.GetAssetBundleHash(p.Name).ToString();
            }
        }
    }

    public class BundleBuilderFake : IBundleBuilder
    {
        private EBuildPipeline _pipeline;
        public BundleBuilderFake(EBuildPipeline pipeline)
        {
            _pipeline = pipeline;
        }


        public void Build(ABBuildContext context)
        {
            UnityEngine.Debug.Log($"{_pipeline} Build");
        }
    }


    public partial class AssetGraph
    {
        public const string CIgnoreAddressName = " ";
        internal UnityEditor.AssetBundleBuild[] GenAssetBundleBuildList_Legacy()
        {
            if (Bundles.Count == 0)
            {
                throw new System.Exception("没有任何资源被打包");
            }

            List<UnityEditor.AssetBundleBuild> builder_list = new List<UnityEditor.AssetBundleBuild>(Bundles.Count);
            foreach (var bundle in Bundles)
            {

                UnityEditor.AssetBundleBuild builder = GenAssetBundleBuild_Legacy(bundle);

                if (builder.assetBundleName == null || builder.assetNames.Length == 0)
                {
                    throw new Exception("有node 为空 " + bundle.Name);
                }
                builder_list.Add(builder);
            }
            return builder_list.ToArray();
        }


        private UnityEditor.AssetBundleBuild GenAssetBundleBuild_Legacy(Bundle bundle)
        {
            List<Asset> asset_list = new List<Asset>();
            GetAssetList(bundle.Assets, asset_list);

            UnityEditor.AssetBundleBuild ret = new UnityEditor.AssetBundleBuild();
            ret.assetBundleName = bundle.Name;
            ret.assetNames = _GetAssetPathList(asset_list);
            ret.addressableNames = _GetAllAddressNames_Legacy(asset_list);
            return ret;
        }

        private static string[] _GetAssetPathList(List<Asset> asset_list)
        {
            string[] ret = new string[asset_list.Count];
            for (int i = 0; i < asset_list.Count; i++)
            {
                ret[i] = asset_list[i].Path;
            }
            return ret;
        }

        private static string[] _GetAllAddressNames_Legacy(List<Asset> asset_list)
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
                    ret[i] = CIgnoreAddressName;
                }
            }
            return ret;
        }
    }

}
