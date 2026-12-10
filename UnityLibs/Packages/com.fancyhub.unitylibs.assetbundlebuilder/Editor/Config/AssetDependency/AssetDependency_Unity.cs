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
    public class AssetDependency_Unity : BuilderAssetDependency, IAssetDependency
    {
        public EBuildPipelineMask BuildPipeline = EBuildPipelineMask.Normal | EBuildPipelineMask.Simulate;

        public List<string> IgnoreAssetPathList = new List<string>();
        public List<string> IngoreExtList = new List<string>() { ".dll", ".cs" };
        public AssetPath<UnityEditor.DefaultAsset>[] AtlasDirs = new AssetPath<UnityEditor.DefaultAsset>[0];

        private UnityDependencyFilter _Filter;
        private UnityDependencyCache _UnityDepCache;
        private UnityAtlasDependencyUtil _AtlasUtil;
        private UnityShaderDependencyUtil _ShaderUtil;
        private UnityAssetFileSizeCache _AssetFileSizeCache;


        public override IAssetDependency GetAssetDependency(ABBuildContext context)
        {
            if (!context.IsSuit(BuildPipeline))
                return null;
            _Filter = new UnityDependencyFilter(IgnoreAssetPathList, IngoreExtList);

            _UnityDepCache = UnityDependencyCache.Create();
            _ShaderUtil = new UnityShaderDependencyUtil();
            _AtlasUtil = new UnityAtlasDependencyUtil();
            _AssetFileSizeCache = UnityAssetFileSizeCache.Create();

            {
                List<string> atlas_dir = new List<string>();
                foreach (var p in AtlasDirs)
                {
                    atlas_dir.Add(p.Path);
                }
                _AtlasUtil.BuildCache(atlas_dir.ToArray());
            }

            context.AddCallback(EBuildStep.CollectAssetDeps, _UnityDepCache);
            context.AddCallback(EBuildStep.CollectAssetDeps, _AssetFileSizeCache);
            context.AddCallback(EBuildStep.UnityBuildBundles, _AssetFileSizeCache);
            return this;
        }

        public (string guid, long fileSize) GetFileInfo(string path, EAssetFileType file_type)
        {
            string guid = UnityEditor.AssetDatabase.AssetPathToGUID(path);
            long size = _AssetFileSizeCache.GetFileSize(path,guid,file_type);
            return (guid, size);
        }        

        public List<string> CollectDirectDeps(string asset_path, EAssetFileType asset_type)
        {
            if (asset_type == EAssetFileType.atlas)
            {
                return new List<string>();
            }
            else if (asset_type == EAssetFileType.texture)
            {
                var ret = _AtlasUtil.ProcessDependency(asset_path, false, null);
                return ret == null ? new List<string>(0) : new List<string>(ret);
            }
            else
            {
                var ret = _Filter.Filter(_UnityDepCache.GetDependencies(asset_path));
                if (asset_type == EAssetFileType.shader)
                {
                    //把临时生成的material和他放在一起
                    _ShaderUtil.Process(asset_path, ret);
                }
                return ret;
            }
        }

        public void OnFinishCollect()
        {
            _UnityDepCache.Save();
            _AssetFileSizeCache.Save();
        }
    }
}
