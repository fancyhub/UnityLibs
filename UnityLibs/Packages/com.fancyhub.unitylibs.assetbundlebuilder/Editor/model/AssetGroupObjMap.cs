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
    /// <summary>
    /// 代表了一个 asset group, 处理asset的循环依赖问题
    /// </summary>
    public class AssetGroupObjMap
    {
        public static int C_ID_GEN = 100000;
        private readonly int Id;
        private List<AssetGroupObj> _AllAssetGroupObjs;
        private Dictionary<string, AssetGroupObj> _Path2AssetGroupObj;

        public AssetGroupObjMap()
        {
            Id = ++C_ID_GEN;
        }

        public IReadOnlyList<AssetGroupObj> GetAllAssetGroupObjs()
        {
            return _AllAssetGroupObjs;
        }

        public AssetGroupObj FindGroupObject(string path)
        {
            _Path2AssetGroupObj.TryGetValue(path, out AssetGroupObj obj);
            return obj;
        }

        public void CalcAssetGroupDepth()
        {
            foreach (var p in _AllAssetGroupObjs)
            {
                p.CalcDepth();
            }
        }

        public static AssetGroupObjMap Create(AssetObjMap assetObjMap)
        {
            var all_asset_objs = assetObjMap.GetAllObjects();

            List<AssetGroupObj> all_group_objs = new List<AssetGroupObj>(all_asset_objs.Count);
            Dictionary<string, AssetGroupObj> path_2_asset_group_obj = new(all_asset_objs.Count);

            //1. 创建
            foreach (var p in all_asset_objs)
            {
                if (path_2_asset_group_obj.TryGetValue(p.Value.FilePath, out AssetGroupObj obj))
                    continue;

                AssetGroupObj asset_group_obj = new AssetGroupObj(p.Value);
                all_group_objs.Add(asset_group_obj);
                foreach (var p2 in asset_group_obj.GetAssets())
                {
                    path_2_asset_group_obj.Add(p2.FilePath, asset_group_obj);
                }
            }

            //2. 依赖
            foreach (AssetGroupObj p in all_group_objs)
            {
                foreach (AssetObj p2 in p.GetAssets())
                {
                    foreach (AssetObj p3 in p2.GetDirectDepObjs())
                    {
                        AssetGroupObj dep_group_obj = path_2_asset_group_obj[p3.FilePath];
                        p.AddDep(dep_group_obj);
                    }
                }
            }

            return new AssetGroupObjMap()
            {
                _AllAssetGroupObjs = all_group_objs,
                _Path2AssetGroupObj = path_2_asset_group_obj,
            };
        }
    }
}
