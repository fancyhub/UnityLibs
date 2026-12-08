/*************************************************************************************
 * Author  : cunyu.fan
 * Time    : 2021/5/17
 * Title   : 
 * Desc    : 
*************************************************************************************/

using System.Collections.Generic;


namespace FH.AssetBundleBuilder.Ed
{
    public partial class BundleNodeMap
    {
        private HashSet<BundleNode> _nodes_set = new HashSet<BundleNode>();
        private Dictionary<string, BundleNode> _named_nodes_dict = new Dictionary<string, BundleNode>();

        private AssetGroupObjMap _asset_group_obj_map;
        public BundleNodeMap(AssetGroupObjMap asset_group_obj_map)
        {
            _asset_group_obj_map = asset_group_obj_map;
        }

        public BundleNode GetNamedNode(string name, bool auto_create)
        {
            _named_nodes_dict.TryGetValue(name, out var node);
            if (node == null && auto_create)
            {
                node = new BundleNode(name);
                _nodes_set.Add(node);
                _named_nodes_dict.Add(name, node);
            }
            return node;
        }
         
        public BundleNode CreateUnamedNode()
        {
            var node = new BundleNode(null);
            _nodes_set.Add(node);
            return node;
        }

        public AssetGroupObjMap GetAssetMap()
        {
            return _asset_group_obj_map;
        }

        public void RebuildNodeDeps()
        {
            foreach (BundleNode node in _nodes_set)
            {
                node._dep_nodes.Clear();
                node._reverse_dep_nodes.Clear();
            }

            foreach (BundleNode node in _nodes_set)
            {
                foreach (AssetGroupObj asset in node)
                {
                    foreach (AssetGroupObj dependency_asset in asset.GetDirectDepAssets())
                    {
                        node.AddDepNode(dependency_asset.BundleNode);
                    }
                }
            }
        }

        public void RebuildVirtualNodeDeps()
        {
            foreach (BundleNode node in _nodes_set)
            {
                node._virtual_dep_nodes.Clear();
                node._virtual_reverse_dep_nodes.Clear();
            }

            foreach (BundleNode node in _nodes_set)
            {
                foreach (AssetGroupObj asset in node)
                {
                    foreach (AssetGroupObj dependency_asset in asset.GetVirtualDirectDepAssets())
                    {
                        node.AddVirtualDepNode(dependency_asset.BundleNode);
                    }
                }
            }
        }

        public HashSet<BundleNode> GetAllNodes()
        {
            return _nodes_set;
        }

        public void FinalCheck()
        {
            //1. 收集所有的
            HashSet<AssetGroupObj> allAssets = new HashSet<AssetGroupObj>(_asset_group_obj_map.GetAllAssetGroupObjs().Count);
            foreach (var p in _asset_group_obj_map.GetAllAssetGroupObjs())
            {
                allAssets.Add(p);
            }
            BuilderLog.Assert(allAssets.Count == _asset_group_obj_map.GetAllAssetGroupObjs().Count);

            //2. 收集
            Dictionary<AssetGroupObj, string> firstSeen = new Dictionary<AssetGroupObj, string>(allAssets.Count);
            foreach (var p in _nodes_set)
            {
                string nodeName = p.GetNodeName();
                foreach (var p2 in p.GetMainObjs())
                {
                    if (firstSeen.TryGetValue(p2, out var prev))
                    {
                        throw new UnityEditor.Build.BuildFailedException(
                            $"{p2.GetFirstAssetFilePath()} is duplicate\n  main_objs of [{nodeName}]\n  first seen in [{prev}]");
                    }
                    firstSeen[p2] = $"main_objs of {nodeName}";
                }

                foreach (var p2 in p.GetDepObjs())
                {
                    if (firstSeen.TryGetValue(p2, out var prev))
                    {
                        throw new UnityEditor.Build.BuildFailedException(
                            $"{p2.GetFirstAssetFilePath()} is duplicate\n  dep_objs of [{nodeName}]\n  first seen in [{prev}]");
                    }
                    firstSeen[p2] = $"dep_objs of {nodeName}";
                }
            }

            //3. 
            if (allAssets.Count == firstSeen.Count)
                return;
            foreach (var p in allAssets)
            {
                if (!firstSeen.ContainsKey(p))
                {
                    throw new UnityEditor.Build.BuildFailedException($"{p.GetFirstAssetFilePath()} is missing");
                }
            }
        }


        public void BuildTags()
        {
            HashSet<BundleNode> tempNodes = new HashSet<BundleNode>();
            foreach (var bundle_node in _nodes_set)
            {
                tempNodes.Clear();
                bundle_node.GetAllDepNodes(tempNodes);

                foreach (var dep_bundle_node in tempNodes)
                {
                    dep_bundle_node.AddTags(bundle_node.Tags);
                }
            }
        }
    }
}
