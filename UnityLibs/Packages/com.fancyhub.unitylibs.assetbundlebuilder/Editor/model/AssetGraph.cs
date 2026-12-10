/*************************************************************************************
 * Author  : cunyu.fan
 * Time    : 2023/12/14
 * Title   : 
 * Desc    : 
*************************************************************************************/

using System;
using System.Collections.Generic;

namespace FH.AssetBundleBuilder.Ed
{
    [Serializable]
    public sealed partial class AssetGraph
    {
        public const string CDefaultName = "graph.json";

        public List<Asset> Assets = new List<Asset>();
        public List<Bundle> Bundles = new List<Bundle>();

        //Path2Asset
        private Dictionary<string, Asset> _AssetDict = new Dictionary<string, Asset>();

        //Name2Asset
        private Dictionary<string, Bundle> _BundleDict = new Dictionary<string, Bundle>();

        [Serializable]
        public sealed class Asset
        {
            public int Index;
            public bool Export;
            public string Path;
            public string Address;
            public string GUID;
            public int[] Deps;
            public string BundleName;
            public long FileSize;

            public string GetAddressableName()
            {
                if (!Export)
                    return null;

                if (!string.IsNullOrEmpty(Address))
                    return Address;
                return Path;
            }
        }

        [Serializable]
        public sealed class Bundle
        {
            public int Index;
            public string Name;
            public string FileHash;
            public int[] Deps;
            public int[] Assets;
            public string[] Tags;
        }


        public void SaveToDir(string dir, string name = CDefaultName)
        {
            string path = System.IO.Path.Combine(dir, name);
            string content = UnityEngine.JsonUtility.ToJson(this, true);
            System.IO.File.WriteAllText(path, content);
        }

        public Bundle FindBundle(string bundleName)
        {
            if (bundleName == null)
                return null;

            _BundleDict.TryGetValue(bundleName, out var bundle);
            return bundle;
        }

        public Asset FindAsset(string asset_path)
        {
            if (asset_path == null)
                return null;
            _AssetDict.TryGetValue(asset_path, out var asset);
            return asset;
        }

        public void GetAssetPathListInBundle(int bundle_index, List<string> out_asset_path_list)
        {
            Bundle bundle = Bundles[bundle_index];
            foreach (var p in bundle.Assets)
            {
                out_asset_path_list.Add(Assets[p].Path);
            }
        }

        public void GetBundleAllDeps(int bundle_index, HashSet<int> out_bundle_index_set)
        {
            Bundle bundle = Bundles[bundle_index];
            if (bundle.Deps == null)
                return;

            foreach (var sub in bundle.Deps)
            {
                if (out_bundle_index_set.Add(sub))
                {
                    GetBundleAllDeps(sub, out_bundle_index_set);
                }
            }
        }

        internal static AssetGraph CreateFromBundleNodeMap(AssetFileMap asset_file_map, BundleNodeMap bundle_map)
        {
            var asset_files = asset_file_map.GetAllFiles();
            List<Asset> assets_list = new List<Asset>(asset_files.Count);
            Dictionary<string, Asset> asset_dict = new Dictionary<string, Asset>(asset_files.Count);

            //1. 建立Asset索引
            {
                foreach (var p in asset_files)
                {
                    var asset = new Asset()
                    {
                        Path = p.Value.FilePath,
                        Export = p.Value.NeedExport,
                        Address = p.Value.AddressName,
                        GUID = p.Value.GUID,
                        BundleName = p.Value.NamedBundleName,
                        FileSize = p.Value.FileSize,
                    };
                    asset_dict.Add(asset.Path, asset);
                    assets_list.Add(asset);
                }

                assets_list.Sort((a, b) => a.Path.CompareTo(b.Path));
                for (int i = 0; i < assets_list.Count; i++)
                {
                    assets_list[i].Index = i;
                }
            }



            //2. 建立Asset依赖
            {
                List<int> temp_deps = new List<int>();

                foreach (var p in asset_files)
                {
                    temp_deps.Clear();
                    foreach (var p2 in p.Value.GetDirectDepFiles())
                    {
                        asset_dict.TryGetValue(p2.FilePath, out Asset asset);
                        if (asset == null)
                        {
                            throw new Exception($"找不到Asset {p2.FilePath}");
                        }
                        temp_deps.Add(asset.Index);
                    }

                    asset_dict.TryGetValue(p.Value.FilePath, out Asset self);
                    if (self == null)
                    {
                        throw new Exception($"找不到Asset {p.Value.FilePath}");
                    }
                    temp_deps.Sort();
                    self.Deps = temp_deps.ToArray();
                }
            }


            HashSet<BundleNode> nodes_set = bundle_map.GetAllNodes();
            List<Bundle> bundles_list = new List<Bundle>(nodes_set.Count);
            Dictionary<string, Bundle> bundle_dict = new Dictionary<string, Bundle>(nodes_set.Count);

            //3. 建立 Bundle 索引
            {
                List<int> temp_assets = new List<int>();

                foreach (BundleNode bundle_node in nodes_set)
                {
                    Bundle bundle = new Bundle()
                    {
                        Name = bundle_node.GetFinalNodeName(),
                    };

                    bundles_list.Add(bundle);
                    bundle_dict.Add(bundle.Name, bundle);

                    temp_assets.Clear();
                    foreach (AssetObj asset_obj in bundle_node)
                    {
                        foreach(AssetFile asset_file in asset_obj.GetFiles())
                        {
                            asset_dict.TryGetValue(asset_file.FilePath, out Asset asset);
                            if (asset == null)
                            {
                                throw new Exception($"找不到Asset {asset_file.FilePath}");
                            }
                            temp_assets.Add(asset.Index);
                        }                        
                    }
                    bundle.Assets = temp_assets.ToArray();
                    bundle.Tags = bundle_node.GenTagsArray();
                }

                bundles_list.Sort((a, b) => a.Name.CompareTo(b.Name));
                for (int i = 0; i < bundles_list.Count; i++)
                {
                    bundles_list[i].Index = i;
                }
            }

            //4. 建立Bundle 依赖
            {
                List<int> temp_deps = new List<int>();
                foreach (BundleNode p in nodes_set)
                {
                    temp_deps.Clear();
                    foreach (BundleNode p2 in p.GetDepNodes())
                    {
                        bundle_dict.TryGetValue(p2.GetFinalNodeName(), out var bundle);
                        if (bundle == null)
                        {
                            throw new Exception($"找不到Bundle {p2.GetFinalNodeName()}");
                        }
                        temp_deps.Add(bundle.Index);
                    }
                    bundle_dict.TryGetValue(p.GetFinalNodeName(), out var self);
                    if (self == null)
                    {
                        throw new Exception($"找不到Bundle {p.GetFinalNodeName()}");
                    }
                    temp_deps.Sort();
                    self.Deps = temp_deps.ToArray();
                }
            }

            return new AssetGraph()
            {
                Assets = assets_list,
                Bundles = bundles_list,
                _AssetDict = asset_dict,
                _BundleDict = bundle_dict,
            };
        }


        public void GetAssetList(int[] assetIndexList, List<Asset> outAssetList)
        {
            if (assetIndexList == null)
                return;

            foreach (var index in assetIndexList)
            {
                outAssetList.Add(Assets[index]);
            }
        }

        public static AssetGraph LoadFromFile(string file_path)
        {
            string content = System.IO.File.ReadAllText(file_path);
            AssetGraph ret = UnityEngine.JsonUtility.FromJson<AssetGraph>(content);

            if (ret == null)
                return ret;

            ret._AssetDict = new Dictionary<string, Asset>(ret.Assets.Count);
            foreach (var p in ret.Assets)
            {
                ret._AssetDict[p.Path] = p;
            }

            ret._BundleDict = new Dictionary<string, Bundle>(ret.Bundles.Count);
            foreach (var p in ret.Bundles)
            {
                ret._BundleDict[p.Name] = p;
            }

            return ret;
        }
    }
}
