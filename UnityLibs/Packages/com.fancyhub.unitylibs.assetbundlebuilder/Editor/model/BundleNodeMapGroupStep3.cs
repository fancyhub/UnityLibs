/*************************************************************************************
 * Author  : cunyu.fan
 * Time    : 2021/5/17
 * Title   :
 * Desc    :
*************************************************************************************/

using System;
using System.Collections.Generic;
using System.Text;

namespace FH.AssetBundleBuilder.Ed
{
    public partial class BundleNodeMap
    {
        public void BuildGroupStep3_BuildOthers(BundleNameDict assetBundleNames, EBundleGroupPolicy policy, IBundleSpliter spliter)
        {
            var builder = new NamedGroupBuilder(this, assetBundleNames, policy);
            builder.Build();

            spliter.Split(this);
            builder.RebuildAndCheckVirtualDeps();
        }

        private readonly struct AssetGroupEdge : IEquatable<AssetGroupEdge>
        {
            public readonly AssetGroupObj From;
            public readonly AssetGroupObj To;

            public AssetGroupEdge(AssetGroupObj from, AssetGroupObj to)
            {
                From = from;
                To = to;
            }

            public bool Equals(AssetGroupEdge other) => From == other.From && To == other.To;
            public override bool Equals(object obj) => obj is AssetGroupEdge other && Equals(other);
            public override int GetHashCode()
            {
                unchecked
                {
                    return ((From?.GetHashCode() ?? 0) * 397) ^ (To?.GetHashCode() ?? 0);
                }
            }
        }

        private sealed class GroupRequest
        {
            public readonly string Name;
            public readonly List<AssetGroupObj> Assets;
            public readonly BundleNode Target;
            public readonly bool IsNew;

            public GroupRequest(string name, List<AssetGroupObj> groups, BundleNode target, bool isNew)
            {
                Name = name;
                Assets = groups;
                Target = target;
                IsNew = isNew;
            }
        }

        private sealed class GroupPreview
        {
            public readonly GroupRequest Request;
            public readonly HashSet<AssetGroupObj> Moving = new HashSet<AssetGroupObj>();
            public readonly HashSet<AssetGroupEdge> Affected = new HashSet<AssetGroupEdge>();
            public readonly HashSet<(BundleNode from, BundleNode to)> ChangedBundleEdges = new HashSet<(BundleNode, BundleNode)>();
            public readonly List<AssetGroupEdge> Breaks = new List<AssetGroupEdge>();
            public string CycleMessage;

            public GroupPreview(GroupRequest request)
            {
                Request = request;
                foreach (var group in request.Assets)
                {
                    if (group.BundleNode != request.Target)
                        Moving.Add(group);
                }
            }

            public BundleNode GetBundle(AssetGroupObj group)
            {
                return Moving.Contains(group) ? Request.Target : group.BundleNode;
            }
        }

        private sealed class NamedGroupBuilder
        {
            private readonly BundleNodeMap _map;
            private readonly BundleNameDict _names;
            private readonly EBundleGroupPolicy _policy;
            private readonly VirtualBundleGraph _graph;

            public NamedGroupBuilder(BundleNodeMap map, BundleNameDict names, EBundleGroupPolicy policy)
            {
                _map = map;
                _names = names;
                _policy = policy;
                _graph = new VirtualBundleGraph(map);
            }

            public void Build()
            {
                if (_policy != EBundleGroupPolicy.Strict && _policy != EBundleGroupPolicy.IgnoreCycleGroupRequest && _policy != EBundleGroupPolicy.AutoBreakGroup)
                    throw new ArgumentOutOfRangeException(nameof(_policy), _policy, "Unknown bundle grouping policy.");

                _graph.RebuildAndCheck();
                _map.RebuildVirtualNodeDeps();
                foreach (var request in CreateRequests())
                    ApplyRequest(request);
            }

            private IEnumerable<GroupRequest> CreateRequests()
            {
                var requests = new SortedDictionary<string, List<AssetGroupObj>>(StringComparer.Ordinal);
                foreach (var group in _map._asset_group_obj_map.GetAllAssetGroupObjs())
                {
                    if (group.IsTopAsset() || !_names.TryGetValue(group, out var name) || string.IsNullOrEmpty(name))
                        continue;
                    if (!requests.TryGetValue(name, out var groups))
                        requests.Add(name, groups = new List<AssetGroupObj>());
                    groups.Add(group);
                }

                foreach (var pair in requests)
                {
                    pair.Value.Sort((a, b) => StringComparer.Ordinal.Compare(GroupKey(a), GroupKey(b)));
                    bool isNew = !_map._named_nodes_dict.TryGetValue(pair.Key, out var target);
                    if (isNew)
                        target = new BundleNode(pair.Key) { _IsSceneNode = pair.Value[0].IsSceneObj() };
                    yield return new GroupRequest(pair.Key, pair.Value, target, isNew);
                }
            }

            private void ApplyRequest(GroupRequest request)
            {
                foreach (var group in request.Assets)
                {
                    if (group.BundleNode == null)
                        throw new UnityEditor.Build.BuildFailedException($"Asset has not been assigned: {GroupKey(group)}");
                    if (request.Target.IsSceneNode() != group.IsSceneObj())
                        throw new UnityEditor.Build.BuildFailedException($"Scene and non-scene assets cannot share bundle [{request.Name}]: {GroupKey(group)}");
                }

                if (request.IsNew)
                    _graph.RegisterNamedBundle(request.Target, request.Name);
                GroupPreview preview = _graph.Preview(request, _policy == EBundleGroupPolicy.AutoBreakGroup);
                if (preview.CycleMessage != null && _policy != EBundleGroupPolicy.AutoBreakGroup)
                {
                    if (request.IsNew)
                        _graph.ForgetNamedBundle(request.Target);
                    if (_policy == EBundleGroupPolicy.Strict)
                        throw new UnityEditor.Build.BuildFailedException(preview.CycleMessage);
                    BuilderLog.Warning($"Ignored bundle request [{request.Name}] because it creates a cycle.");
                    return;
                }

                Commit(preview);
            }

            private void Commit(GroupPreview preview)
            {
                var request = preview.Request;
                _graph.Commit(preview);
                foreach (var edge in preview.Breaks)
                {
                    edge.From.BreakVirtualDep(edge.To);
                    BuilderLog.Warning($"Virtual dependency removed: {GroupKey(edge.From)} -> {GroupKey(edge.To)}");
                }
                if (request.IsNew)
                {
                    _map._named_nodes_dict.Add(request.Name, request.Target);
                    _map._nodes_set.Add(request.Target);
                }

                var oldBundles = new HashSet<BundleNode>();
                foreach (var group in request.Assets)
                {
                    var oldBundle = group.BundleNode;
                    if (oldBundle == request.Target)
                    {
                        oldBundle._dep_objs.Remove(group);
                        if (!oldBundle._main_objs.Contains(group))
                            request.Target.MoveToMain(group, AssetGroupObj.EAssignState.OwnBundle);
                        else
                            group.AssignState = AssetGroupObj.EAssignState.OwnBundle;
                    }
                    else
                    {
                        request.Target.MoveToMain(group, AssetGroupObj.EAssignState.OwnBundle);
                        oldBundles.Add(oldBundle);
                    }
                    group.DepOwner = null;
                }
                foreach (var oldBundle in oldBundles)
                    RemoveEmptyOrPromoteShared(oldBundle);
                _graph.SyncChangedBundleDeps(preview);
            }

            private void RemoveEmptyOrPromoteShared(BundleNode node)
            {
                if (_graph.IsNamedBundle(node) || node._main_objs.Count != 0)
                    return;
                if (node._dep_objs.Count == 0)
                {
                    _map._nodes_set.Remove(node);
                    return;
                }

                var deps = new List<AssetGroupObj>(node._dep_objs);
                deps.Sort((a, b) => StringComparer.Ordinal.Compare(GroupKey(a), GroupKey(b)));
                node._dep_objs.Clear();
                foreach (var dep in deps)
                {
                    dep.DepOwner = null;
                    node.MoveToMain(dep, AssetGroupObj.EAssignState.SharedBundle);
                }
            }

            public void RebuildAndCheckVirtualDeps()
            {
                _graph.RebuildAndCheck();
                _map.RebuildVirtualNodeDeps();
                _graph.CopyToBundleDeps();
            }
        }

        private sealed class VirtualBundleGraph
        {
            private readonly BundleNodeMap _map;
            private readonly Dictionary<BundleNode, string> _bundleNames = new Dictionary<BundleNode, string>();
            private readonly Dictionary<BundleNode, Dictionary<BundleNode, HashSet<AssetGroupEdge>>> _edges
                = new Dictionary<BundleNode, Dictionary<BundleNode, HashSet<AssetGroupEdge>>>();

            public VirtualBundleGraph(BundleNodeMap map)
            {
                _map = map;
                foreach (var pair in map._named_nodes_dict)
                    _bundleNames.Add(pair.Value, pair.Key);
            }

            public void RegisterNamedBundle(BundleNode node, string name) => _bundleNames.Add(node, name);
            public void ForgetNamedBundle(BundleNode node) => _bundleNames.Remove(node);
            public bool IsNamedBundle(BundleNode node) => _bundleNames.ContainsKey(node);

            public void RebuildAndCheck()
            {
                _edges.Clear();
                foreach (var asset in _map._asset_group_obj_map.GetAllAssetGroupObjs())
                {
                    if (asset.BundleNode == null || !_map._nodes_set.Contains(asset.BundleNode))
                        throw new UnityEditor.Build.BuildFailedException($"Asset has not been assigned: {GroupKey(asset)}");
                    foreach (var dep in asset.GetVirtualDirectDepAssets())
                    {
                        if (dep.BundleNode == null || !_map._nodes_set.Contains(dep.BundleNode))
                            throw new UnityEditor.Build.BuildFailedException($"Dependency has not been assigned: {GroupKey(dep)}");
                        AddEdge(asset.BundleNode, dep.BundleNode, new AssetGroupEdge(asset, dep));
                    }
                }
                CheckExistingCycles();
            }

            public GroupPreview Preview(GroupRequest request, bool breakCycles)
            {
                var preview = new GroupPreview(request);
                foreach (AssetGroupObj asset in preview.Moving)
                {
                    foreach (var dependent in asset.GetVirtualDirectReverseDepAssets())
                        preview.Affected.Add(new AssetGroupEdge(dependent, asset));
                    foreach (var dep in asset.GetVirtualDirectDepAssets())
                        preview.Affected.Add(new AssetGroupEdge(asset, dep));
                }
                foreach (var edge in preview.Affected)
                {
                    preview.ChangedBundleEdges.Add((edge.From.BundleNode, edge.To.BundleNode));
                    preview.ChangedBundleEdges.Add((preview.GetBundle(edge.From), preview.GetBundle(edge.To)));
                }

                MoveEdges(preview, true);
                try
                {
                    var cycle = FindCycle(request.Target);
                    if (cycle != null)
                        preview.CycleMessage = DescribeCycle(request, cycle);
                    while (cycle != null && breakCycles)
                    {
                        var edge = ChooseBreak(preview.Moving, cycle);
                        if (edge.From == null)
                            throw new UnityEditor.Build.BuildFailedException(DescribeCycle(request, cycle));
                        RemoveEdge(preview.GetBundle(edge.From), preview.GetBundle(edge.To), edge);
                        preview.Breaks.Add(edge);
                        cycle = FindCycle(request.Target);
                    }
                }
                finally
                {
                    // The graph is restored even when previewing or cycle reporting fails.
                    foreach (var edge in preview.Breaks)
                        AddEdge(preview.GetBundle(edge.From), preview.GetBundle(edge.To), edge);
                    MoveEdges(preview, false);
                }
                return preview;
            }

            public void Commit(GroupPreview preview)
            {
                MoveEdges(preview, true);
                foreach (var edge in preview.Breaks)
                    RemoveEdge(preview.GetBundle(edge.From), preview.GetBundle(edge.To), edge);
            }

            public void SyncChangedBundleDeps(GroupPreview preview)
            {
                foreach (var pair in preview.ChangedBundleEdges)
                {
                    if (pair.from == pair.to)
                        continue;
                    if (_edges.TryGetValue(pair.from, out var targets) && targets.ContainsKey(pair.to))
                        pair.from.AddVirtualDepNode(pair.to);
                    else
                    {
                        pair.from._virtual_dep_nodes.Remove(pair.to);
                        pair.to._virtual_reverse_dep_nodes.Remove(pair.from);
                    }
                }
            }

            public void CopyToBundleDeps()
            {
                foreach (var node in _map._nodes_set)
                {
                    node._dep_nodes.Clear();
                    node._reverse_dep_nodes.Clear();
                }
                foreach (var pair in _edges)
                    foreach (var target in pair.Value.Keys)
                        pair.Key.AddDepNode(target);
            }

            private void MoveEdges(GroupPreview preview, bool apply)
            {
                foreach (var edge in preview.Affected)
                {
                    var oldFrom = edge.From.BundleNode;
                    var oldTo = edge.To.BundleNode;
                    var newFrom = preview.GetBundle(edge.From);
                    var newTo = preview.GetBundle(edge.To);
                    if (apply)
                    {
                        RemoveEdge(oldFrom, oldTo, edge);
                        AddEdge(newFrom, newTo, edge);
                    }
                    else
                    {
                        RemoveEdge(newFrom, newTo, edge);
                        AddEdge(oldFrom, oldTo, edge);
                    }
                }
            }

            private void AddEdge(BundleNode from, BundleNode to, AssetGroupEdge edge)
            {
                if (from == to) return;
                if (!_edges.TryGetValue(from, out var targets))
                    _edges.Add(from, targets = new Dictionary<BundleNode, HashSet<AssetGroupEdge>>());
                if (!targets.TryGetValue(to, out var assets))
                    targets.Add(to, assets = new HashSet<AssetGroupEdge>());
                assets.Add(edge);
            }

            private void RemoveEdge(BundleNode from, BundleNode to, AssetGroupEdge edge)
            {
                if (from == to) return;
                if (!_edges.TryGetValue(from, out var targets) || !targets.TryGetValue(to, out var assets) || !assets.Remove(edge))
                    throw new InvalidOperationException("Virtual bundle dependencies are inconsistent.");
                if (assets.Count == 0) targets.Remove(to);
                if (targets.Count == 0) _edges.Remove(from);
            }

            private List<BundleNode> FindCycle(BundleNode start)
            {
                var parents = new Dictionary<BundleNode, BundleNode> { [start] = null };
                var queue = new Queue<BundleNode>();
                queue.Enqueue(start);
                while (queue.Count != 0)
                {
                    var node = queue.Dequeue();
                    if (!_edges.TryGetValue(node, out var targets)) continue;
                    var sorted = new List<BundleNode>(targets.Keys);
                    sorted.Sort((a, b) => StringComparer.Ordinal.Compare(BundleKey(a), BundleKey(b)));
                    foreach (var next in sorted)
                    {
                        if (next == start)
                        {
                            var path = new List<BundleNode>();
                            for (var current = node; current != null; current = parents[current])
                                path.Add(current);
                            path.Reverse();
                            path.Add(start);
                            return path;
                        }
                        if (parents.ContainsKey(next)) continue;
                        parents.Add(next, node);
                        queue.Enqueue(next);
                    }
                }
                return null;
            }

            private AssetGroupEdge ChooseBreak(HashSet<AssetGroupObj> moving, List<BundleNode> cycle)
            {
                var incoming = new List<AssetGroupEdge>();
                var outgoing = new List<AssetGroupEdge>();
                for (int i = 0; i + 1 < cycle.Count; i++)
                {
                    foreach (var edge in _edges[cycle[i]][cycle[i + 1]])
                    {
                        if (moving.Contains(edge.To) && !moving.Contains(edge.From)) incoming.Add(edge);
                        else if (moving.Contains(edge.From) && !moving.Contains(edge.To)) outgoing.Add(edge);
                    }
                }
                incoming.Sort(CompareAssetEdges);
                outgoing.Sort(CompareAssetEdges);
                if (incoming.Count == 0) return outgoing.Count == 0 ? default : outgoing[0];
                if (outgoing.Count == 0) return incoming[0];
                return incoming.Count <= outgoing.Count ? incoming[0] : outgoing[0];
            }

            private static int CompareAssetEdges(AssetGroupEdge a, AssetGroupEdge b)
            {
                int result = StringComparer.Ordinal.Compare(GroupKey(a.From), GroupKey(b.From));
                return result != 0 ? result : StringComparer.Ordinal.Compare(GroupKey(a.To), GroupKey(b.To));
            }

            private string DescribeCycle(GroupRequest request, List<BundleNode> cycle)
            {
                var text = new StringBuilder();
                if (request != null)
                    text.AppendLine($"Putting {request.Assets.Count} asset group(s) in bundle [{request.Name}] creates a cycle.");
                else
                    text.AppendLine("The virtual bundle graph already contains a cycle.");
                for (int i = 0; i + 1 < cycle.Count; i++)
                {
                    var assets = new List<AssetGroupEdge>(_edges[cycle[i]][cycle[i + 1]]);
                    assets.Sort(CompareAssetEdges);
                    text.AppendLine($"  [{BundleKey(cycle[i])}] -> [{BundleKey(cycle[i + 1])}]: {DescribeAssetEdge(assets[0].From, assets[0].To)}");
                }
                if (request != null)
                    text.AppendLine($"Change the assignment to [{request.Name}] for the assets shown above or their related assets.");
                return text.ToString();
            }

            private static string DescribeAssetEdge(AssetGroupObj from, AssetGroupObj to)
            {
                string fromPath = null;
                string toPath = null;
                foreach (var asset in from.GetAssets())
                {
                    foreach (var dep in asset.GetDirectDepObjs())
                    {
                        if (!to.Contains(dep)) continue;
                        int comparison = fromPath == null ? -1 : StringComparer.Ordinal.Compare(asset.FilePath, fromPath);
                        if (comparison < 0 || (comparison == 0 && StringComparer.Ordinal.Compare(dep.FilePath, toPath) < 0))
                        {
                            fromPath = asset.FilePath;
                            toPath = dep.FilePath;
                        }
                    }
                }

                return fromPath != null
                    ? $"{fromPath} -> {toPath}"
                    : $"asset group [{GroupKey(from)}] -> asset group [{GroupKey(to)}]";
            }

            private void CheckExistingCycles()
            {
                var indegree = new Dictionary<BundleNode, int>();
                foreach (var node in _map._nodes_set) indegree.Add(node, 0);
                foreach (var targets in _edges.Values)
                    foreach (var target in targets.Keys) indegree[target]++;
                var queue = new Queue<BundleNode>();
                foreach (var pair in indegree)
                    if (pair.Value == 0) queue.Enqueue(pair.Key);
                int count = 0;
                while (queue.Count != 0)
                {
                    var node = queue.Dequeue();
                    count++;
                    if (!_edges.TryGetValue(node, out var targets)) continue;
                    foreach (var target in targets.Keys)
                        if (--indegree[target] == 0) queue.Enqueue(target);
                }
                if (count == indegree.Count) return;
                var remaining = new List<BundleNode>();
                foreach (var pair in indegree)
                    if (pair.Value != 0) remaining.Add(pair.Key);
                remaining.Sort((a, b) => StringComparer.Ordinal.Compare(BundleKey(a), BundleKey(b)));
                foreach (var node in remaining)
                {
                    var cycle = FindCycle(node);
                    if (cycle != null)
                        throw new UnityEditor.Build.BuildFailedException(DescribeCycle(null, cycle));
                }
                throw new UnityEditor.Build.BuildFailedException("The virtual bundle graph contains a cycle.");
            }

            private string BundleKey(BundleNode node)
            {
                if (_bundleNames.TryGetValue(node, out var name)) return "bundle:" + name;
                string key = null;
                foreach (var asset in node)
                {
                    var path = GroupKey(asset);
                    if (key == null || StringComparer.Ordinal.Compare(path, key) < 0) key = path;
                }
                return "shared:" + key;
            }
        }

        private static string GroupKey(AssetGroupObj asset)
        {
            string key = null;
            foreach (var inner_asset in asset.GetAssets())
                if (key == null || StringComparer.Ordinal.Compare(inner_asset.FilePath, key) < 0) key = inner_asset.FilePath;
            return key;
        }
    }     
}
