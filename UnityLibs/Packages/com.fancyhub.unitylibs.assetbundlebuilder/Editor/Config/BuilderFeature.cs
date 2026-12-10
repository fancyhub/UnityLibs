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
    public enum EBuildPipeline
    {
        Normal,
        Simulate,
    }

    [Flags]
    public enum EBuildPipelineMask
    {
        Normal = 1 << EBuildPipeline.Normal,
        Simulate = 1 << EBuildPipeline.Simulate,
    }

    public enum EBundleGroupPolicy
    {
        Strict,//严格
        IgnoreCycleGroupRequest, //忽略把asset 放到某个指定bundle的操作, bundle之间无循环依赖
        AutoBreakGroup, //自动断开Asset之间的依赖,假装在生成过程中让bundle之间无循环依赖, 但是最终结果会产生bundle之间的循环依赖
    }

    public enum EBundleSplitPolicy
    {
        None,
        Pure,
        BundleSize,
    }

    public class ABBuildContextUserData
    {
        private Dictionary<string, System.Object> _Data = new();
        public void Set(string key, System.Object value)
        {
            _Data[key] = value;
        }

        public System.Object Get(string key)
        {
            _Data.TryGetValue(key, out System.Object value);
            return value;
        }

        public T Get<T>(string key) where T : class
        {
            if (!_Data.TryGetValue(key, out var v))
                return null;
            return (T)v;
        }
    }


    public enum EBuildStep
    {
        CollectAssetDeps,
        UnityBuildBundles,
        Max,
    }

    public static class BuildContextUserDataDefine
    {
        public const string AssetGraphInput = "AssetGraphInput"; //AssetGraph

        public const string SbpBuildResult = "SBPBuildResult"; //UnityEditor.Build.Pipeline.Interfaces.IBundleBuildResults
    }

    public interface IBuildStepCallback
    {
        public void OnBuildStep(EBuildStep step, ABBuildContext context);
    }

    public class ABBuildContext
    {
        public BuildTarget Target;
        public EBuildPipeline Pipeline;
        public string OutputDir;
        public DateTime StartTime;

        public EBundleGroupPolicy BundleGroupPolicy;

        // 中途的输出
        public AssetGraph AssetGraph;

        public ABBuildContextUserData UserData = new ABBuildContextUserData();

        private List<IBuildStepCallback>[] BuildStepCalbacks = new List<IBuildStepCallback>[(int)EBuildStep.Max];

        public void AddCallback(EBuildStep step, IBuildStepCallback callback)
        {
            if (step < 0 || step >= EBuildStep.Max || callback == null)
                return;
            var list = BuildStepCalbacks[(int)step];
            if (list == null)
            {
                list = new List<IBuildStepCallback>();
                BuildStepCalbacks[(int)step] = list;
            }
            list.Add(callback);
        }

        public void InvokeCallbacks(EBuildStep step)
        {
            if (step < 0 || step >= EBuildStep.Max)
                return;
            var list = BuildStepCalbacks[(int)step];
            if (list == null)
                return;            
            foreach(var p in list.ToArray())
            {
                p.OnBuildStep(step, this);
            }
        }
       

        public bool IsSuit(EBuildPipelineMask mask)
        {
            uint m = 1u << (int)Pipeline;

            return (((uint)mask) & m) != 0;
        }
    }



    /// <summary>
    /// 1/6 ab打包前,预处理
    /// </summary>
    public interface IPreBuild
    {
        void OnPreBuild(ABBuildContext context);
    }

    /// <summary>
    /// 1/6 ab打包前,预处理
    /// </summary>
    public abstract class BuilderPreBuild : ScriptableObject, IPreBuild
    {
        public bool Enable = true;
        public abstract void OnPreBuild(ABBuildContext context);
    }


    /// <summary>
    /// 2/6 ab打包前, asset 收集
    /// </summary>
    public interface IAssetCollector
    {
        public List<(string path, string address)> GetAllAssets(ABBuildContext context);
    }

    /// <summary>
    /// 2/6 ab打包前, asset 收集
    /// </summary>
    public abstract class BuilderAssetCollector : ScriptableObject
    {
        public bool Enable = true;
        public abstract IAssetCollector GetAssetCollector(ABBuildContext context);
    }

    /// <summary>
    /// 3/6 ab打包前, 资源依赖的收集
    /// </summary>
    public interface IAssetDependency
    {
        List<string> CollectDirectDeps(string path, EAssetFileType asset_type);
        (string guid, long fileSize) GetFileInfo(string path, EAssetFileType file_type);        
    }
    /// <summary>
    /// 3/6 ab打包前, 资源依赖的收集
    /// </summary>
    public abstract class BuilderAssetDependency : ScriptableObject
    {
        public abstract IAssetDependency GetAssetDependency(ABBuildContext context);
    }

    /// <summary>
    /// 4/6 ab打包前, 确定每个asset对应的ab名字
    /// </summary>
    public interface IBundleRuler
    {
        /// <summary>
        /// 获取 资源路径 对应的包名
        /// 如果返回空: 就找下一个 Ruler
        /// 如果最终为空, 就说明不需要明确指定, 通过自动分包, 如果该资源没有被任何 其他资源引用, 最终会报错
        /// </summary>        
        public string GetBundleName(ABBuildContext context, string asset_path, EAssetFileType asset_type, bool need_export);
    }
    /// <summary>
    /// 4/6 ab打包前, 确定每个asset对应的ab名字
    /// </summary>
    public abstract class BuilderBundleRuler : ScriptableObject
    {
        public bool Enable = true;
        public string RulerName;
        public abstract IBundleRuler GetBundleRuler(ABBuildContext context);
    }


    /// <summary>
    /// 5/6 ab打包后, 给每个ab包增加tags
    /// </summary>
    public interface ITagRuler
    {
        public void GenTags(ABBuildContext context, string bundle_name, List<string> assets_list, HashSet<string> out_tags);
    }

    /// <summary>
    /// 5/6 ab打包后, 给每个ab包增加tags
    /// </summary>
    public abstract class BuilderTagRuler : ScriptableObject
    {
        public string Name;
        public bool Enable = true;

        public abstract ITagRuler GetTagRuler(ABBuildContext context);
    }

    public interface IBundleBuilder
    {
        public void Build(ABBuildContext context);
    }


    /// <summary>
    /// 6/6 ab打包后, 后处理, 主要是处理manifest
    /// </summary>
    public interface IPostBuild
    {
        void OnPostBuild(ABBuildContext context);
    }
    /// <summary>
    /// 6/6 ab打包后, 后处理, 主要是处理manifest
    /// </summary>
    public abstract class BuilderPostBuild : ScriptableObject, IPostBuild
    {
        public bool Enable = true;
        public abstract void OnPostBuild(ABBuildContext context);
    }

    public abstract class AssetInput : ScriptableObject, IPreBuild, IAssetCollector, IBundleRuler, ITagRuler
    {
        [System.Serializable]
        public struct CacheItem
        {
            public string Path;
            public string AddressName;
            public string BundleName;
            public string[] Tags;
        }

        private Dictionary<string, CacheItem> _CacheDict = new Dictionary<string, CacheItem>();
        private DateTime _CacheTime;


        public virtual List<(string path, string address)> GetAllAssets(ABBuildContext context)
        {
            OnPreBuild(context);
            List<(string path, string address)> ret = new List<(string path, string address)>(_CacheDict.Count);
            foreach (var p in _CacheDict)
            {
                ret.Add((p.Key, p.Value.AddressName));
            }
            return ret;
        }

        public virtual string GetBundleName(ABBuildContext context, string asset_path, EAssetFileType asset_type, bool need_export)
        {
            OnPreBuild(context);
            if (!_CacheDict.TryGetValue(asset_path, out var item))
                return null;

            return item.BundleName;
        }

        public virtual void GenTags(ABBuildContext context, string bundle_name, List<string> assets_list, HashSet<string> out_tags)
        {
            OnPreBuild(context);
            foreach (var asset_path in assets_list)
            {
                if (!_CacheDict.TryGetValue(asset_path, out var item) || item.Tags == null || item.Tags.Length == 0)
                    continue;

                foreach (var p in item.Tags)
                    out_tags.Add(p);
            }
        }

        public virtual void OnPreBuild(ABBuildContext context)
        {
            if (_CacheTime == context.StartTime)
                return;
            _CacheTime = context.StartTime;
            _CacheDict.Clear();

            var t = BuildCache();
            if (t != null)
            {
                _CacheDict.EnsureCapacity(t.Count);
                foreach (var p in t)
                {
                    _CacheDict[p.Path] = p;
                }
            }
        }

        protected abstract List<CacheItem> BuildCache();

    }
}
