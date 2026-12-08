/*************************************************************************************
 * Author  : cunyu.fan
 * Time    : 2021/5/17
 * Title   :
 * Desc    :
*************************************************************************************/

using System.Collections.Generic;

namespace FH.AssetBundleBuilder.Ed
{
    // Step 2: 从顶层资源开始，沿依赖方向分组。
    public partial class BundleNodeMap
    {
        public void BuildGroupStep2_BuildTop(BundleNameDict asset_bundle_names)
        {
            new BuildGroupStep2BuildTop(this, asset_bundle_names).Build();
        }

        private class BuildGroupStep2BuildTop
        {
            private BundleNodeMap _bundle_node_map;
            private BundleNameDict _asset_bundle_names;

            private BundleNode _sharedBundle = null;

            public BuildGroupStep2BuildTop(BundleNodeMap node_map, BundleNameDict asset_bundle_names)
            {
                _bundle_node_map = node_map;
                this._asset_bundle_names = asset_bundle_names;
            }

            public void Build()
            {
                var allAssets = _bundle_node_map.GetAssetMap().GetAllAssetGroupObjs();

                // 顶层资源没有被其他资源依赖，先按名称放进对应的包。
                foreach (AssetGroupObj asset in allAssets)
                {
                    if (!asset.IsTopAsset())
                        continue;

                    if (!_asset_bundle_names.TryGetValue(asset, out var name) || string.IsNullOrEmpty(name))
                        throw new UnityEditor.Build.BuildFailedException($"Asset has no bundle name: {asset.GetFirstAssetFilePath()}");

                    BundleNode bundle = _bundle_node_map.GetNamedNode(name, false);
                    if (bundle == null)
                    {
                        bundle = _bundle_node_map.GetNamedNode(name, true);
                        bundle._IsSceneNode = asset.IsSceneObj();
                    }
                    else if (bundle.IsSceneNode() != asset.IsSceneObj())
                    {
                        throw new UnityEditor.Build.BuildFailedException($"Scene and non-scene assets cannot share bundle [{name}]: {asset.GetFirstAssetFilePath()}");
                    }
                    bundle.MoveToMain(asset, AssetGroupObj.EAssignState.OwnBundle);
                }

                // 等待所有直接引用者分配完成，再决定资源的归属。                
                var ready = new Queue<AssetGroupObj>();
                RemainModel remain_model = new RemainModel(ready, allAssets);

                for (; ; )
                {
                    for (; ; )
                    {
                        if (ready.Count == 0)
                            break;

                        AssetGroupObj asset = ready.Dequeue();

                        BundleNode owner = null;
                        bool multipleOwners = false;
                        {
                            foreach (var dependent in asset.GetDirectReverseDepAssets())
                            {
                                var bundle = dependent.BundleNode;
                                if (owner == null)
                                    owner = bundle;
                                else if (owner != bundle)
                                {
                                    multipleOwners = true;
                                    break;
                                }
                            }
                        }

                        if (asset.IsSceneObj())
                        {
                            //_GetNamedBundle(asset).MoveToMain(asset, AssetGroupObj.EAssignState.OwnBundle);
                            throw new UnityEditor.Build.BuildFailedException($"there is error in processing asset {asset.GetFirstAssetFilePath()}");
                        }
                        else if (owner != null && !multipleOwners && !owner.IsSceneNode())
                        {
                            asset.DepOwner = owner;
                            owner.MoveToDep(asset, AssetGroupObj.EAssignState.DepOfBundle);
                        }
                        else
                        {
                            _GetSharedBundle().MoveToMain(asset, AssetGroupObj.EAssignState.SharedBundle);
                        }
                    }
                    remain_model.Process();
                    if (ready.Count == 0)
                        break;
                }

                if (!remain_model.IsEmpty())
                {
                    foreach (var group in remain_model.GetRemainSet())
                    {
                        throw new UnityEditor.Build.BuildFailedException($"Cannot assign asset; its reverse dependencies were not assigned: {group.GetFirstAssetFilePath()}");
                    }
                }
            }

            private class RemainModel
            {
                private Queue<AssetGroupObj> _ReadyQueue;
                private HashSet<AssetGroupObj> _HashSet1;
                private HashSet<AssetGroupObj> _HashSet2;
                private HashSet<AssetGroupObj> _Current;

                public RemainModel(Queue<AssetGroupObj> readyQueue, IReadOnlyList<AssetGroupObj> all_asset)
                {
                    _ReadyQueue = readyQueue;
                    _HashSet1 = new HashSet<AssetGroupObj>(all_asset.Count);
                    _HashSet2 = new HashSet<AssetGroupObj>(all_asset.Count);
                    _Current = _HashSet1;

                    foreach (var p in all_asset)
                    {
                        if (p.BundleNode != null)
                            continue;

                        if (_IsReady(p))
                            readyQueue.Enqueue(p);
                        else
                            _Current.Add(p);
                    }
                }

                public void Process()
                {
                    var nextSet = _Current == _HashSet1 ? _HashSet2 : _HashSet1;
                    nextSet.Clear();
                    foreach (var p in _Current)
                    {
                        if (_IsReady(p))
                            _ReadyQueue.Enqueue(p);
                        else
                            nextSet.Add(p);
                    }
                    _Current = nextSet;
                }

                public HashSet<AssetGroupObj> GetRemainSet()
                {
                    return _Current;
                }

                public bool IsEmpty()
                {
                    return _Current.Count == 0;
                }

                private bool _IsReady(AssetGroupObj obj)
                {
                    int count = 0;
                    foreach (var dependent in obj.GetDirectReverseDepAssets())
                    {
                        if (dependent.BundleNode == null)
                            count++;
                    }
                    return count == 0;
                }
            }

            private BundleNode _GetSharedBundle()
            {
                if (_sharedBundle == null)
                {
                    _sharedBundle = _bundle_node_map.CreateUnamedNode();
                }
                return _sharedBundle;
            }

        }
    }
}
