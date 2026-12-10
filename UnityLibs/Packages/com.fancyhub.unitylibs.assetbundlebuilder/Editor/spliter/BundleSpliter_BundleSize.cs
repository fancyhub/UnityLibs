/*************************************************************************************
 * Author  : cunyu.fan
 * Time    : 2021/5/17
 * Title   : 
 * Desc    : 
*************************************************************************************/

using System;
using System.Collections.Generic;


namespace FH.AssetBundleBuilder.Ed
{
    internal class BundleSpliter_BundleSize : IBundleSpliter
    {
        private readonly long _size;
        private readonly bool _SplitNamedBundle;
        public BundleSpliter_BundleSize(bool splitNamedBundle, long size)
        {
            if (size <= 0)
                throw new ArgumentOutOfRangeException(nameof(size), "Bundle size must be positive.");
            _size = size;
            _SplitNamedBundle = splitNamedBundle;
        }

        public void Split(BundleNodeMap nodeMap)
        {
            Split(nodeMap.GetAllNodes());
            nodeMap.RefreshNamedNodesAfterSplit();
        }

        public void Split(HashSet<BundleNode> nodes)
        {
            var seen = new HashSet<AssetObj>();
            foreach (var node in nodes)
            {
                foreach (var asset in node)
                {
                    if (asset.BundleNode != node || !seen.Add(asset))
                        throw new UnityEditor.Build.BuildFailedException($"Invalid or duplicate asset: {asset.keyFilePath}");
                }
            }

            foreach (var asset in seen)
            {
                foreach (var dep in asset.GetDirectDepAssets())
                    ValidateDependency(dep, nodes, seen);
                foreach (var dep in asset.GetVirtualDirectDepAssets())
                    ValidateDependency(dep, nodes, seen);
            }

            if (_SplitNamedBundle)
                SplitNamedBundles(nodes);

            SplitSharedBundles(nodes);

            foreach (var node in nodes)
            {
                node._dep_nodes.Clear();
                node._reverse_dep_nodes.Clear();
                node._virtual_dep_nodes.Clear();
                node._virtual_reverse_dep_nodes.Clear();
            }
            foreach (var node in nodes)
            {
                foreach (var asset in node)
                {
                    foreach (var dep in asset.GetDirectDepAssets())
                        node.AddDepNode(dep.BundleNode);
                    foreach (var dep in asset.GetVirtualDirectDepAssets())
                        node.AddVirtualDepNode(dep.BundleNode);
                }
            }
        }

        private void SplitNamedBundles(HashSet<BundleNode> nodes)
        {
            var candidates = new List<BundleNode>();
            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var node in nodes)
            {
                if (!node.HasBundleName)
                    continue;
                if (!names.Add(node.GetNodeName()))
                    throw new UnityEditor.Build.BuildFailedException($"Duplicate bundle name: {node.GetNodeName()}");
                if (node.GetMainObjs().Count > 0)
                    candidates.Add(node);
            }
            candidates.Sort((a, b) => StringComparer.Ordinal.Compare(a.GetNodeName(), b.GetNodeName()));

            var plans = new List<(BundleNode source, List<List<AssetObj>> parts)>();
            foreach (var node in candidates)
            {
                var parts = CreateParts(node, true);
                if (parts.Count > 1)
                {
                    for (int i = 0; i < parts.Count; i++)
                    {
                        var name = GetSplitName(node, i);
                        if (!names.Add(name))
                            throw new UnityEditor.Build.BuildFailedException($"Split bundle name already exists: {name}");
                    }
                    plans.Add((node, parts));
                }
            }

            var pending = new HashSet<AssetObj>();
            foreach (var plan in plans)
            {
                foreach (var dep in plan.source.GetDepObjs())
                    pending.Add(dep);

                for (int i = 0; i < plan.parts.Count; i++)
                {
                    var bundle = new BundleNode(GetSplitName(plan.source, i))
                    {
                        _IsSceneNode = plan.source.IsSceneNode()
                    };
                    bundle.AddTags(plan.source.Tags);
                    foreach (var asset in plan.parts[i])
                        bundle.MoveToMain(asset, AssetObj.EAssignState.OwnBundle);
                    nodes.Add(bundle);
                }
            }

            AssignNamedDependencies(nodes, pending);
            foreach (var plan in plans)
                nodes.Remove(plan.source);
        }

        private static string GetSplitName(BundleNode source, int index)
        {
            return $"{source.GetNodeName()}_{index + 1}";
        }

        private static void AssignNamedDependencies(HashSet<BundleNode> nodes, HashSet<AssetObj> pending)
        {
            var remaining = new Dictionary<AssetObj, int>();
            var ready = new SortedSet<AssetObj>(AssetObj.Comparer);
            foreach (var asset in pending)
            {
                int count = 0;
                foreach (var dependent in asset.GetVirtualDirectReverseDepAssets())
                    if (pending.Contains(dependent))
                        count++;
                remaining.Add(asset, count);
                if (count == 0 && !ready.Add(asset))
                    throw new UnityEditor.Build.BuildFailedException($"Duplicate asset path: {asset.keyFilePath}");
            }

            var sharedBundles = new Dictionary<HashSet<BundleNode>, BundleNode>(HashSet<BundleNode>.CreateSetComparer());
            int processed = 0;
            while (ready.Count > 0)
            {
                var asset = ready.Min;
                ready.Remove(asset);
                var owners = new HashSet<BundleNode>();
                foreach (var dependent in asset.GetVirtualDirectReverseDepAssets())
                    owners.Add(dependent.BundleNode);

                BundleNode owner = null;
                if (owners.Count == 1)
                    foreach (var bundle in owners)
                        owner = bundle;

                if (asset.IsScene())
                    throw new UnityEditor.Build.BuildFailedException($"Cannot assign scene dependency: {asset.keyFilePath}");
                if (owner != null && !owner.IsSceneNode())
                    owner.MoveToDep(asset, AssetObj.EAssignState.DepOfBundle);
                else
                {
                    if (!sharedBundles.TryGetValue(owners, out var shared))
                    {
                        shared = new BundleNode(null);
                        sharedBundles.Add(owners, shared);
                        nodes.Add(shared);
                    }
                    shared.MoveToMain(asset, AssetObj.EAssignState.SharedBundle);
                }

                processed++;
                foreach (var dep in asset.GetVirtualDirectDepAssets())
                {
                    if (remaining.TryGetValue(dep, out int count))
                    {
                        remaining[dep] = --count;
                        if (count == 0 && !ready.Add(dep))
                            throw new UnityEditor.Build.BuildFailedException($"Duplicate asset path: {dep.keyFilePath}");
                    }
                }
            }
            if (processed != pending.Count)
                throw new UnityEditor.Build.BuildFailedException("Cannot assign cyclic virtual dependencies after splitting named bundles.");
        }

        private void SplitSharedBundles(HashSet<BundleNode> nodes)
        {
            var candidates = new List<BundleNode>();
            foreach (var node in nodes)
            {
                if (node.HasBundleName || node.IsSceneNode() || node.GetMainObjs().Count == 0)
                    continue;
                bool isShared = true;
                foreach (var asset in node.GetMainObjs())
                {
                    if (asset.AssignState != AssetObj.EAssignState.SharedBundle)
                    {
                        isShared = false;
                        break;
                    }
                }
                if (isShared)
                    candidates.Add(node);
            }
            candidates.Sort((a, b) => AssetObj.Comparer.Compare(GetFirstAsset(a), GetFirstAsset(b)));
            var plans = new List<(BundleNode source, List<List<AssetObj>> parts)>();
            foreach (var node in candidates)
            {
                var parts = CreateParts(node, false);
                if (parts.Count > 1)
                    plans.Add((node, parts));
            }
            foreach (var plan in plans)
            {
                foreach (var part in plan.parts)
                {
                    var bundle = new BundleNode(null);
                    bundle.AddTags(plan.source.Tags);
                    foreach (var asset in part)
                        bundle.MoveToMain(asset, AssetObj.EAssignState.SharedBundle);
                    nodes.Add(bundle);
                }
                nodes.Remove(plan.source);
            }
        }

        private static void ValidateDependency(AssetObj dep, HashSet<BundleNode> nodes, HashSet<AssetObj> assets)
        {
            if (dep.BundleNode == null || !nodes.Contains(dep.BundleNode) || !assets.Contains(dep))
                throw new UnityEditor.Build.BuildFailedException($"Unassigned dependency: {dep.keyFilePath}");
        }

        private static AssetObj GetFirstAsset(BundleNode node)
        {
            AssetObj first = null;
            foreach (var asset in node)
                if (first == null || AssetObj.Comparer.Compare(asset, first) < 0)
                    first = asset;
            return first;
        }

        private List<List<AssetObj>> CreateParts(BundleNode node, bool named)
        {
            var remaining = new Dictionary<AssetObj, int>();
            var main = named ? new HashSet<AssetObj>(node.GetMainObjs()) : null;
            var depBeforeMain = new HashSet<AssetObj>();
            if (named && NeedsNamedSplit(node))
            {
                // A dependency between two main assets may move to a shared bundle.
                var queue = new Queue<AssetObj>(main);
                var visited = new HashSet<AssetObj>(main);
                while (queue.Count > 0)
                {
                    var asset = queue.Dequeue();
                    foreach (var dependent in asset.GetVirtualDirectReverseDepAssets())
                    {
                        if (dependent.BundleNode != node || !visited.Add(dependent))
                            continue;
                        if (!main.Contains(dependent))
                            depBeforeMain.Add(dependent);
                        queue.Enqueue(dependent);
                    }
                }
            }
            foreach (var asset in node)
            {
                if (asset.IsScene() != node.IsSceneNode() || (!named && asset.AssignState == AssetObj.EAssignState.OwnBundle))
                    throw new UnityEditor.Build.BuildFailedException($"Cannot split asset in bundle [{node.GetNodeName()}]: {asset.keyFilePath}");
                if (asset.FileSize < 0)
                    throw new UnityEditor.Build.BuildFailedException($"Invalid asset size: {asset.keyFilePath}");
                remaining.Add(asset, 0);
            }

            foreach (var asset in node)
                foreach (var dep in asset.GetVirtualDirectDepAssets())
                    if (dep.BundleNode == node)
                        remaining[dep]++;

            var ready = new SortedSet<AssetObj>(AssetObj.Comparer);
            foreach (var pair in remaining)
                if (pair.Value == 0 && !ready.Add(pair.Key))
                    throw new UnityEditor.Build.BuildFailedException($"Duplicate asset path: {pair.Key.keyFilePath}");

            var parts = new List<List<AssetObj>>();
            List<AssetObj> current = null;
            long currentSize = 0;
            int processed = 0;
            // Keep topological order when filling size-limited parts.
            while (ready.Count != 0)
            {
                var asset = ready.Min;
                ready.Remove(asset);
                if (!named || main.Contains(asset))
                {
                    if (current == null || (current.Count != 0 && asset.FileSize > _size - currentSize))
                    {
                        current = new List<AssetObj>();
                        parts.Add(current);
                        currentSize = 0;
                    }
                    current.Add(asset);
                    currentSize += asset.FileSize;
                }
                else if (depBeforeMain.Contains(asset))
                {
                    current = null;
                }
                processed++;

                foreach (var dep in asset.GetVirtualDirectDepAssets())
                {
                    if (dep.BundleNode != node)
                        continue;
                    int count = --remaining[dep];
                    if (count == 0 && !ready.Add(dep))
                        throw new UnityEditor.Build.BuildFailedException($"Duplicate asset path: {dep.keyFilePath}");
                }
            }

            if (processed != remaining.Count)
                throw new UnityEditor.Build.BuildFailedException($"Cannot split cyclic assets in bundle [{node.GetNodeName()}].");
            return parts;
        }

        private bool NeedsNamedSplit(BundleNode node)
        {
            long remainingSize = _size;
            foreach (var asset in node.GetMainObjs())
            {
                if (asset.FileSize < 0)
                    throw new UnityEditor.Build.BuildFailedException($"Invalid asset size: {asset.keyFilePath}");
                if (asset.FileSize > remainingSize)
                    return true;
                remainingSize -= asset.FileSize;
            }
            return false;
        }
    }

    internal partial class BundleNode
    {
        internal bool HasBundleName => _Name != null;
    }

    internal partial class BundleNodeMap
    {
        internal void RefreshNamedNodesAfterSplit()
        {
            _named_nodes_dict.Clear();
            foreach (var node in _nodes_set)
                if (node.HasBundleName)
                    _named_nodes_dict.Add(node.GetNodeName(), node);
        }
    }
}
