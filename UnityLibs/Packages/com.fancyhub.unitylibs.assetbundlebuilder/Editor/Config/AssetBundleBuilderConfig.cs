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

    [CreateAssetMenu(fileName = "AssetBundleBuilderConfig", menuName = "fancyhub/AssetBundleBuilderConfig")]
    public class AssetBundleBuilderConfig : ScriptableObject
    {
        private static AssetBundleBuilderConfig _Default;
        public const string CPath = "Assets/fancyhub/AssetBundleBuilderConfig.asset";

        [SerializeField]
        private string _OutputDir = "ProjTemp/BuildRes/Output/{Target}";


        public string GetOutputDir(UnityEditor.BuildTarget target)
        {
            return _OutputDir.Replace("{Target}", target.Ext2DirName());
        }

        public string GetOutputDir()
        {
            return GetOutputDir(EditorUserBuildSettings.activeBuildTarget);
        }



        [HideInInspector] public List<BuilderAssetCollector> AssetCollector = new List<BuilderAssetCollector>();
        [HideInInspector] public List<BuilderAssetDependency> AssetDependency = new List<BuilderAssetDependency>();

        public EBundleGroupPolicy BundleGroupPolicy = EBundleGroupPolicy.Strict;
        public BundleSpliterConfig BundleSpliter = new BundleSpliterConfig();

        [HideInInspector] public List<BuilderBundleRuler> BundleRulers = new List<BuilderBundleRuler>();
        [HideInInspector] public List<BuilderTagRuler> TagRulers = new List<BuilderTagRuler>();

        public BundleBuilder BundleBuilder = new BundleBuilder();

        [HideInInspector] public List<BuilderPreBuild> PreBuild = new List<BuilderPreBuild>();

        [HideInInspector] public List<BuilderPostBuild> PostBuild = new List<BuilderPostBuild>();

        public IAssetCollector GetAssetCollector(ABBuildContext context)
        {
            return new AssetCollectorGroup(AssetCollector, context);
        }

        public IAssetDependency GetAssetDependency(ABBuildContext context)
        {
            foreach (var p in AssetDependency)
            {
                var ret = p.GetAssetDependency(context);
                if (ret != null)
                    return ret;
            }
            Debug.LogError("AssetDependency 是空的", this);
            throw new Exception($"AssetDependency 是空的 {AssetDatabase.GetAssetPath(this)} ");
        }

        public IBundleRuler GetBundleRuler(ABBuildContext context)
        {
            return new BuilderBundleRulerGroup(BundleRulers, context);
        }

        public ITagRuler GetTagRuler(ABBuildContext context)
        {
            return new BuilderTagRulerGroup(TagRulers, context);
        }

        public static AssetBundleBuilderConfig GetDefault()
        {
            if (_Default != null)
                return _Default;
            _Default = AssetDatabase.LoadAssetAtPath<AssetBundleBuilderConfig>(CPath);
            if (_Default == null)
            {
                Debug.LogError("加载 AssetBundleBuilderConfig 失败 " + CPath);
            }
            return _Default;
        }


        private sealed class BuilderTagRulerGroup : ITagRuler
        {
            private List<ITagRuler> _Rulers;
            public BuilderTagRulerGroup(List<BuilderTagRuler> rulers, ABBuildContext context)
            {
                _Rulers = new List<ITagRuler>();
                if (rulers != null)
                {
                    foreach (var p in rulers)
                    {
                        if (p == null || !p.Enable)
                            continue;
                        var r = p.GetTagRuler(context);
                        if (r != null)
                            _Rulers.Add(r);
                    }
                }
            }
            public void GenTags(ABBuildContext context, string bundle_name, List<string> assets_list, HashSet<string> out_tags)
            {
                foreach (var p in _Rulers)
                {
                    p.GenTags(context, bundle_name, assets_list, out_tags);
                }
            }
        }


        private sealed class BuilderBundleRulerGroup : IBundleRuler
        {
            private List<IBundleRuler> _Rulers;
            public BuilderBundleRulerGroup(List<BuilderBundleRuler> rulers, ABBuildContext context)
            {
                _Rulers = new List<IBundleRuler>();
                if (rulers != null)
                {
                    foreach (var p in rulers)
                    {
                        if (p == null || !p.Enable)
                            continue;
                        var r = p.GetBundleRuler(context);
                        if (r != null)
                            _Rulers.Add(r);
                    }
                }

                UnityEngine.Debug.Assert(_Rulers.Count > 0, "规则为空");
            }

            public string GetBundleName(ABBuildContext context, string asset_path, EAssetFileType asset_type, bool need_export)
            {
                foreach (var p in _Rulers)
                {
                    string ret = p.GetBundleName(context, asset_path, asset_type, need_export);
                    if (ret != null)
                        return ret;
                }
                return null;
            }

        }


        private sealed class AssetCollectorGroup : IAssetCollector
        {
            private List<IAssetCollector> _Collectors;
            public AssetCollectorGroup(List<BuilderAssetCollector> collectors, ABBuildContext context)
            {
                _Collectors = new List<IAssetCollector>();
                if (collectors != null)
                {
                    foreach (var p in collectors)
                    {
                        if (p == null || !p.Enable)
                            continue;
                        var r = p.GetAssetCollector(context);
                        if (r != null)
                            _Collectors.Add(r);
                    }
                }

                UnityEngine.Debug.Assert(_Collectors.Count > 0, "Collector为空");
            }

            public List<(string path, string address)> GetAllAssets(ABBuildContext context)
            {
                //1. 先获得所有list
                List<List<(string path, string address)>> tempList = new List<List<(string path, string address)>>();
                int count = 0;
                foreach (var p in _Collectors)
                {
                    var t = p.GetAllAssets(context);
                    if (t == null || t.Count == 0)
                        continue;
                    tempList.Add(t);
                    count += t.Count;
                }


                //2. 只保留一份
                Dictionary<string, string> tempDict = new Dictionary<string, string>(count);
                foreach (var list in tempList)
                {
                    foreach (var item in list)
                    {
                        tempDict[item.path] = item.address;
                    }
                }

                //3. 生成最终的列表
                List<(string path, string address)> ret = new List<(string path, string address)>(tempDict.Count);
                foreach (var p in tempDict)
                {
                    ret.Add((p.Key, p.Value));
                }
                return ret;
            }
        }
    }

    [Serializable]
    public class BundleSpliterConfig
    {
        [Serializable]
        public class PlatformBundleSpliterConfig
        {
            public EBundleSplitPolicy Policy;

            //4M一个包
            [Min(4)]
            public long BundleSizeInMB = 4;
            public bool SplitNamedBundle = true;

            internal IBundleSpliter CreateSpliter(ABBuildContext context)
            {
                switch (Policy)
                {
                    default:
                        return new BundleSpliter_None();

                    case EBundleSplitPolicy.None:
                        return new BundleSpliter_None();

                    case EBundleSplitPolicy.Pure:
                        return new BundleSpliter_Pure();

                    case EBundleSplitPolicy.BundleSize:
                        return new BundleSpliter_BundleSize(SplitNamedBundle,BundleSizeInMB * 1024 * 1024);
                }
            }

        }

        public PlatformBundleSpliterConfig Android;
        public PlatformBundleSpliterConfig IOS;
        public PlatformBundleSpliterConfig Windows;
        public PlatformBundleSpliterConfig OSX;
        internal IBundleSpliter CreateSpliter(ABBuildContext context)
        {
            switch (context.Target)
            {
                case BuildTarget.Android:
                    return Android.CreateSpliter(context);
                case BuildTarget.iOS:
                    return Android.CreateSpliter(context);
                case BuildTarget.StandaloneWindows:
                case BuildTarget.StandaloneWindows64:
                    return Windows.CreateSpliter(context);
                case BuildTarget.StandaloneOSX:
                    return OSX.CreateSpliter(context);
                default:
                    throw new NotImplementedException($"平台 {context.Target} 未实现");
            }
        }
    }


    [Serializable]
    public class BundleBuilder
    {
        public enum EBuildType
        {
            Legacy,
            SBP_Simple,
            SBP_Custom,
        }

        public EBuildType BuildType = EBuildType.Legacy;
        public BuilderParam Android;
        public BuilderParam IOS;
        public BuilderParam Windows;
        public BuilderParam OSX;

        public BuilderParam GetBuilderParam(UnityEditor.BuildTarget target)
        {
            switch (target)
            {
                case BuildTarget.Android:
                    return Android;
                case BuildTarget.iOS:
                    return IOS;
                case BuildTarget.StandaloneWindows:
                case BuildTarget.StandaloneWindows64:
                    return Windows;
                case BuildTarget.StandaloneOSX:
                    return OSX;
                default:
                    throw new NotImplementedException($"平台 {target} 未实现");
            }
        }

        public IBundleBuilder CreateBuilder(ABBuildContext context)
        {
            if (context.Pipeline != Ed.EBuildPipeline.Normal)
                return new BundleBuilderFake(context.Pipeline);

            BuilderParam p = GetBuilderParam(context.Target);

            switch (BuildType)
            {
                case EBuildType.Legacy:
                    return new BundleBuilderLegacy(p);

                case EBuildType.SBP_Simple:
                    return new BundleBuilderSbpSimple(p);

                case EBuildType.SBP_Custom:
                    return new BundleBuilderSbpCustom(p);

                default:
                    return null;
            }
        }
    }



    [Serializable]
    public partial class BuilderParam
    {
        public BuildAssetBundleOptions BuildOptions = //BuildAssetBundleOptions.UncompressedAssetBundle
                                            BuildAssetBundleOptions.ChunkBasedCompression
                                           | BuildAssetBundleOptions.StrictMode;

        [Serializable]
        public partial class SBPParamConfig
        {
            public UnityEngine.CompressionType Compression = UnityEngine.CompressionType.Lz4HC;
            public UnityEditor.Build.Content.ContentBuildFlags BuildFlags;
            public UnityEditor.Build.Player.ScriptCompilationOptions ScriptOptions;
            public bool UseCache = true;
            public string CacheServerHost;
            public int CacheServerPort = 8126;
            public bool WriteLinkXML;
        }

        public SBPParamConfig SBPParam = new SBPParamConfig();
    }
}
