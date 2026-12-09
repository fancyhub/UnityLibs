/*************************************************************************************
 * Author  : cunyu.fan
 * Time    : 2021/5/17
 * Title   : 
 * Desc    : 
*************************************************************************************/

using System.Collections.Generic;


namespace FH.AssetBundleBuilder.Ed
{
    internal interface IBundleSpliter
    {
        void Split(BundleNodeMap nodeMap);
        void Split(HashSet<BundleNode> nodes);
    }

    internal class BundleSpliter_Greed : IBundleSpliter
    {
        public void Split(BundleNodeMap nodeMap)
        {
        }

        public void Split(HashSet<BundleNode> nodes)
        {
        }
    }

    internal class BundleSpliter_Pure : IBundleSpliter
    {
        public void Split(BundleNodeMap nodeMap)
        {
            Split(nodeMap.GetAllNodes());
        }

        public void Split(HashSet<BundleNode> nodes)
        {
            var sharedNodes = new HashSet<BundleNode>();
            foreach (var node in nodes)
            {
                foreach (var asset in node.GetMainObjs())
                {
                    if (asset.AssignState == AssetObj.EAssignState.SharedBundle)
                    {
                        sharedNodes.Add(node);
                        break;
                    }
                }
            }

            var sharedAssets = new HashSet<AssetObj>();
            foreach (var node in sharedNodes)
            {
                foreach (var asset in node)
                {
                    if (asset.AssignState == AssetObj.EAssignState.OwnBundle || asset.IsScene())
                        throw new UnityEditor.Build.BuildFailedException($"Cannot split a named or scene asset: {asset.keyFilePath}");
                    if (asset.BundleNode != node || !sharedAssets.Add(asset))
                        throw new UnityEditor.Build.BuildFailedException($"Invalid or duplicate shared asset: {asset.keyFilePath}");
                }
            }

            var owners = new Dictionary<AssetObj, HashSet<BundleNode>>(sharedAssets.Count);
            var remaining = new Dictionary<AssetObj, int>(sharedAssets.Count);
            var ready = new Queue<AssetObj>();
            foreach (var asset in sharedAssets)
            {
                var assetOwners = new HashSet<BundleNode>();
                int count = 0;
                foreach (var dependent_asset in asset.GetVirtualDirectReverseDepAssets())
                {
                    if (dependent_asset.BundleNode == null || !nodes.Contains(dependent_asset.BundleNode))
                        throw new UnityEditor.Build.BuildFailedException($"Unassigned dependent: {dependent_asset.keyFilePath}");
                    if (sharedAssets.Contains(dependent_asset))
                        count++;
                    else
                        assetOwners.Add(dependent_asset.BundleNode);
                }
                owners.Add(asset, assetOwners);
                if (count == 0)
                    ready.Enqueue(asset);
                else
                    remaining.Add(asset, count);
            }

            // 共享资源的引用者也可能是共享资源，沿依赖方向传播原始包集合。
            while (ready.Count > 0)
            {
                var asset = ready.Dequeue();
                foreach (var dependency_asset in asset.GetVirtualDirectDepAssets())
                {
                    if (!sharedAssets.Contains(dependency_asset))
                        continue;
                    owners[dependency_asset].UnionWith(owners[asset]);
                    if (--remaining[dependency_asset] == 0)
                    {
                        remaining.Remove(dependency_asset);
                        ready.Enqueue(dependency_asset);
                    }
                }
            }

            if (remaining.Count != 0)
            {
                foreach (var asset in remaining.Keys)
                    throw new UnityEditor.Build.BuildFailedException($"Cannot split cyclic shared assets: {asset.keyFilePath}");
            }

            foreach (var node in nodes)
            {
                foreach (var asset in node)
                {
                    foreach (var dependency_asset in asset.GetVirtualDirectDepAssets())
                    {
                        if (dependency_asset.BundleNode == null || !nodes.Contains(dependency_asset.BundleNode))
                            throw new UnityEditor.Build.BuildFailedException($"Unassigned dependency: {dependency_asset.keyFilePath}");
                    }
                }
            }

            var ownerBundles = new Dictionary<HashSet<BundleNode>, BundleNode>(HashSet<BundleNode>.CreateSetComparer());
            foreach (var asset in sharedAssets)
            {
                var assetOwners = owners[asset];
                if (!ownerBundles.TryGetValue(assetOwners, out var bundle))
                {
                    bundle = new BundleNode(null);
                    ownerBundles.Add(assetOwners, bundle);
                    nodes.Add(bundle);
                }
                bundle.MoveToMain(asset, AssetObj.EAssignState.SharedBundle);
            }

            foreach (var node in sharedNodes)
                nodes.Remove(node);

            foreach (var node in nodes)
            {
                node.GetDepNodes().Clear();
                node._reverse_dep_nodes.Clear();
            }
            foreach (var node in nodes)
            {
                foreach (var asset in node)
                {
                    foreach (var dependency_asset in asset.GetVirtualDirectDepAssets())
                        node.AddDepNode(dependency_asset.BundleNode);
                }
            }
        }
    }
}
