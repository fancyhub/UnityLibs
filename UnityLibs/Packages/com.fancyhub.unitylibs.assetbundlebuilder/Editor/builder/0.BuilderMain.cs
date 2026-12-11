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
    public static partial class BuilderMain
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
            EBuildPipeline pipeline = EBuildPipeline.Normal)
        {
            Debug.Log($"Build Asset Bundle With Config {AssetDatabase.GetAssetPath(config)}", config);
            ABBuildContext context = new ABBuildContext()
            {
                Target = target,
                Pipeline = pipeline,
                OutputDir = config.GetOutputDir(target),
                BundleGroupPolicy = config.BundleGroupPolicy,

                StartTime = DateTime.Now,

                AssetGraph = null,
            };

            BuilderTimer.Intend = 0;
            using var _ = new BuilderTimer("Build Bundles");
            int cur_step = 1;
            int total_steps = 10;

            //1. 预处理
            using (new BuilderTimer("Pre Build", cur_step++, total_steps))
            {
                foreach (var p in config.PreBuild)
                {
                    if (p != null && p.Enable)
                        p.OnPreBuild(context);
                }
            }

            //2. 获取所有可寻址的资源
            List<(string path, string address)> fileList = null;
            using (new BuilderTimer("Collect Assets", cur_step++, total_steps))
            {
                IAssetCollector assetCollection = config.GetAssetCollector(context);
                fileList = assetCollection.GetAllAssets(context);
            }

            //3. 添加到 AssetObjMap, 建立依赖关系
            AssetFileMap assetFileMap = new AssetFileMap();
            using (new BuilderTimer("Collect Asset Deps", cur_step++, total_steps))
            {
                IAssetDependency assetDep = config.GetAssetDependency(context);
                foreach (var file in fileList)
                {
                    assetFileMap.AddObject(file.path, file.address, assetDep);
                }

                context.InvokeCallbacks(EBuildStep.CollectAssetDeps);
            }

            //4. 收集名字
            using (new BuilderTimer("Collect Bundle Names", cur_step++, total_steps))
            {
                IBundleRuler bundle_ruler = config.GetBundleRuler(context);
                foreach (var p in assetFileMap.GetAllFiles())
                {
                    AssetFile file = p.Value;
                    string bundle_name = bundle_ruler.GetBundleName(context, file.FilePath, file.FileType, file.NeedExport);
                    if (!string.IsNullOrEmpty(bundle_name))
                        file.NamedBundleName = bundle_name;

                }
            }

            //5. 创建asset group obj 
            AssetObjMap assetObjMap = null;
            using (new BuilderTimer("Create Asset Group Map", cur_step++, total_steps))
            {
                assetObjMap = AssetObjMap.Create(assetFileMap);
                assetObjMap.CalcAssetDepth();
            }


            //6. 分组
            BundleNodeMap bundleMap = new BundleNodeMap(assetObjMap);
            using (new BuilderTimer("Group Bundles", cur_step++, total_steps))
            {
                IBundleSpliter spliter = config.BundleSpliter.CreateSpliter(context);
                try
                {
                    bundleMap.BuildGroup(context, spliter);

                    bundleMap.FinalCheck();
                }
                catch (Exception ex)
                {
                    //BuilderLog.Error(ex);
                    AssetGraph graph = AssetGraph.CreateFromBundleNodeMap(assetFileMap, bundleMap);
                    graph.SaveToDir(context.OutputDir, "graph_failed.json");
                    throw ex;
                }
            }

            // 7. 打tags
            using (new BuilderTimer("Add Tags", cur_step++, total_steps))
            {
                ITagRuler tag_rule = config.GetTagRuler(context);
                List<string> asset_list = new List<string>(100);
                foreach (var bundle in bundleMap.GetAllNodes())
                {
                    string bundle_name = bundle.GetNodeName();
                    asset_list.Clear();
                    foreach (AssetObj asset_group in bundle)
                    {
                        foreach (AssetFile asset_obj in asset_group.GetFiles())
                            asset_list.Add(asset_obj.FilePath);
                    }
                    tag_rule.GenTags(context, bundle_name, asset_list, bundle.Tags);
                }

                bundleMap.BuildTags();
            }

            //8. 生成 Graph
            using (new BuilderTimer("Gen Graph", cur_step++, total_steps))
            {
                context.AssetGraph = AssetGraph.CreateFromBundleNodeMap(assetFileMap, bundleMap);
            }

            //9. 生成
            using (new BuilderTimer("Build Unity Bundles", cur_step++, total_steps))
            {
                FileUtil.CreateDir(context.OutputDir);
                IBundleBuilder bundleBuilder = config.BundleBuilder.CreateBuilder(context);
                bundleBuilder.Build(context);

                context.InvokeCallbacks(EBuildStep.UnityBuildBundles);
            }


            //10. 后处理
            using (new BuilderTimer("Post Build", cur_step++, total_steps))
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
