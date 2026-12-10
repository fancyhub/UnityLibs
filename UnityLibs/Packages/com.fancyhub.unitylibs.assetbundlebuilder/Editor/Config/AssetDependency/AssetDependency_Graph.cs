/*************************************************************************************
 * Author  : cunyu.fan
 * Time    : 2023/12/14
 * Title   : 
 * Desc    : 
*************************************************************************************/

using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace FH.AssetBundleBuilder.Ed
{
    /// <summary>
    /// 依赖收集工具
    /// </summary>
    public class AssetDependency_Graph : BuilderAssetDependency, IAssetDependency
    {
        public EBuildPipelineMask Pipeline = EBuildPipelineMask.Simulate;
        private AssetGraph _graph;

        public override IAssetDependency GetAssetDependency(ABBuildContext context)
        {
            if (!context.IsSuit(Pipeline))
                return null;

            _graph = context.AssetGraphInput;
            return this;
        }

        public List<string> CollectDirectDeps(string asset_path, EAssetFileType asset_type)
        {
            var asset = _graph.FindAsset(asset_path);

            if (asset == null || asset.Deps == null || asset.Deps.Length == 0)
                return new List<string>();

            List<string> deps = new List<string>(asset.Deps.Length);
            foreach (var p in asset.Deps)
            {
                deps.Add(_graph.Assets[p].Path);
            }
            return deps;
        }

        public (string guid, long fileSize) GetFileInfo(string path, EAssetFileType file_type)
        {
            if (path == null)
                return ("no_guid",0);

            var asset = _graph.FindAsset(path);
            if (asset == null)
                return ("no_guid", 0);
            return (asset.GUID,asset.FileSize);
        }
        
        public void OnFinishCollect()
        {
        }
    }
}
