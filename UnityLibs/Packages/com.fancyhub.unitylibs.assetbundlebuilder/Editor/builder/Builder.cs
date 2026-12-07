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
    public static partial class Builder
    {
        [MenuItem("Tools/FancyHub/Res/AssetBundle/Build")]
        public static void Build()
        {
            AssetBundleBuilderConfig config = AssetBundleBuilderConfig.GetDefault();
            Build(config, EditorUserBuildSettings.activeBuildTarget, EBuildPipeline.Normal);
        }

        [MenuItem("Tools/FancyHub/Res/AssetBundle/Asset Graph Viewer")]
        public static void ShowAssetGraphWindow()
        {
            AssetGraphViewWindow.Open();
        }

        public static ABBuildContext Build(
            AssetBundleBuilderConfig config,
            UnityEditor.BuildTarget target,
            EBuildPipeline pipeline = EBuildPipeline.Normal,
            System.Object userData = null)
        {
            ABBuildContext context = new ABBuildContext()
            {
                Target = target,
                Pipeline = pipeline,
                OutputDir = config.GetOutputDir(target),

                StartTime = DateTime.Now,

                UserData = userData,

                AssetGraph = null,
            };

            BuilderTimer.Intend = 0;
            using var _ = new BuilderTimer("Build Bundles");
            int cur_step = 1;
            int total_steps = 9;

            //1. 预处理
            using (new BuilderTimer($"{cur_step++}/{total_steps}. Pre Build"))
            {
                foreach (var p in config.PreBuild)
                {
                    if (p != null && p.Enable)
                        p.OnPreBuild(context);
                }
            }

            //2. 获取所有可寻址的资源
            List<(string path, string address)> fileList = null;
            using (new BuilderTimer($"{cur_step++}/{total_steps}. Collect"))
            {
                IAssetCollector assetCollection = config.GetAssetCollector(context);
                fileList = assetCollection.GetAllAssets(context);
            }

            //3. 添加到 AssetObjMap, 建立依赖关系
            AssetObjMap assetMap = new AssetObjMap();
            using (new BuilderTimer($"{cur_step++}/{total_steps}. Dep"))
            {
                IAssetDependency assetDep = config.GetAssetDependency(context);
                assetMap.SetDepCollection(assetDep);
                foreach (var file in fileList)
                {
                    assetMap.AddObject(file.path, file.address);
                }

                assetDep.OnFinishCollect();
            }
            //assetMap.CheckCycleDep();

            //4. 分组
            BundleNodeMap bundleMap = new BundleNodeMap();
            using (new BuilderTimer($"{cur_step++}/{total_steps}. Group"))
            {
                IBundleRuler bundle_ruler = config.GetBundleRuler(context);
                foreach (var file in fileList)
                {
                    var asset = assetMap.FindObject(file.path);

                    string bundle_name = bundle_ruler.GetBundleName(context, asset.FilePath, asset.AssetType, asset.NeedExport);
                    if (!string.IsNullOrEmpty(bundle_name))
                        bundleMap.Add(asset, bundle_name);
                }
                bundleMap.Build();
            }


            //5. 检查完整性, 是否 AssetMap里面所有的资源都有对应的包
            using (new BuilderTimer($"{cur_step++}/{total_steps}. Check Group"))
            {
                bundleMap.CheckAllAssetsInBundle(assetMap.GetAllObjects());
            }


            // 6. 打tags
            using (new BuilderTimer($"{cur_step++}/{total_steps}. Add Tags"))
            {
                ITagRuler tag_rule = config.GetTagRuler(context);
                List<string> asset_list = new List<string>(100);
                foreach (var bundle in bundleMap.GetAllNodes())
                {
                    string bundle_name = bundle.GetNodeName(false);
                    asset_list.Clear();
                    foreach (AssetObj asset in bundle)
                    {
                        asset_list.Add(asset.FilePath);
                    }
                    tag_rule.GenTags(context, bundle_name, asset_list, bundle.Tags);
                }

                bundleMap.BuildTags();
            }

            //7. 生成 Graph
            using (new BuilderTimer($"{cur_step++}/{total_steps}. Gen Graph"))
            {
                context.AssetGraph = AssetGraph.CreateFromBundleNodeMap(bundleMap);
            }

            //8. 生成
            FileUtil.CreateDir(context.OutputDir);
            using (new BuilderTimer($"{cur_step++}/{total_steps}. Build Bundles"))
            {
                IBundleBuilder bundleBuilder = config.BundleBuilder.CreateBuilder(context);
                bundleBuilder.Build(context);
            }


            //9. 后处理
            using (new BuilderTimer($"{cur_step++}/{total_steps}. Post Build"))
            {
                foreach (var p in config.PostBuild)
                {
                    if (p == null || !p.Enable)
                        continue;

                    p.OnPostBuild(context);
                }
                return context;
            }
        }
    }
}
