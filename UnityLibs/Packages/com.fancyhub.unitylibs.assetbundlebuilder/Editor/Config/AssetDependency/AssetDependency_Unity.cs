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

        public UnityDependencyUtil _UnityDepCollection;
        private AssetDependencyCache _UnityDepCache;
        public AtlasDependencyUtil _AtlasUtil;
        public Dictionary<string, List<string>> _ShaderDeps;


        public override IAssetDependency GetAssetDependency(ABBuildContext context)
        {
            if (!context.IsSuit(BuildPipeline))
                return null;

            _UnityDepCache = AssetDependencyCache.Create();
            _UnityDepCollection = new UnityDependencyUtil(_UnityDepCache, IgnoreAssetPathList, IngoreExtList);

            _AtlasUtil = new AtlasDependencyUtil();
            List<string> atlas_dir = new List<string>();
            foreach (var p in AtlasDirs)
            {
                atlas_dir.Add(p.Path);
            }
            _AtlasUtil.BuildCache(atlas_dir.ToArray());

            var config = ShaderDBAsset.Load();
            if (config == null)
                _ShaderDeps = new Dictionary<string, List<string>>();
            else
                _ShaderDeps = config.EdGetShaderMaterialDict();
            return this;
        }

        public string FileGuid(string path)
        {
            return UnityEditor.AssetDatabase.AssetPathToGUID(path);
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
            else if (asset_type == EAssetFileType.shader)
            {
                var ret = _UnityDepCollection.CollectDirectDeps(asset_path, asset_type);
                _ShaderDeps.TryGetValue(asset_path, out var list);
                if (list != null)
                    ret.AddRange(list);
                return ret;
            }
            else
            {
                return _UnityDepCollection.CollectDirectDeps(asset_path, asset_type);
            }
        }

        public void OnFinishCollect()
        {
            _UnityDepCache.Save();
        }
    }
}
