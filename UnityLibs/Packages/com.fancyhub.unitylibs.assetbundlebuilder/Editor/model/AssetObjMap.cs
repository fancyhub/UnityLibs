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
    internal class AssetObjMap
    {
        public static int C_ID_GEN = 100000;
        private readonly int Id;
        private List<AssetObj> _AllAssetObjs;
        private Dictionary<string, AssetObj> _Path2AssetObj;

        public AssetObjMap()
        {
            Id = ++C_ID_GEN;
        }

        public IReadOnlyList<AssetObj> GetAllAssetObjs()
        {
            return _AllAssetObjs;
        }

        public AssetObj FindGroupObject(string path)
        {
            _Path2AssetObj.TryGetValue(path, out AssetObj obj);
            return obj;
        }

        public void CalcAssetDepth()
        {
            foreach (var p in _AllAssetObjs)
            {
                p.CalcDepth();
            }
        }

        public static AssetObjMap Create(AssetFileMap assetFileMap)
        {
            var all_files = assetFileMap.GetAllFiles();

            List<AssetObj> all_objs = new List<AssetObj>(all_files.Count);
            Dictionary<string, AssetObj> path_2_asset_obj = new(all_files.Count);

            //1. 创建
            foreach (var p in all_files)
            {
                if (path_2_asset_obj.TryGetValue(p.Value.FilePath, out AssetObj obj))
                    continue;

                AssetObj asset_obj = new AssetObj(p.Value);
                all_objs.Add(asset_obj);
                foreach (AssetFile p2 in asset_obj.GetFiles())
                {
                    path_2_asset_obj.Add(p2.FilePath, asset_obj);
                }
            }

            //2. 依赖
            foreach (AssetObj asset_obj in all_objs)
            {
                foreach (AssetFile file in asset_obj.GetFiles())
                {
                    foreach (AssetFile dep_file in file.GetDirectDepFiles())
                    {
                        AssetObj dep_obj = path_2_asset_obj[dep_file.FilePath];
                        asset_obj.AddDep(dep_obj);
                    }
                }
            }

            return new AssetObjMap()
            {
                _AllAssetObjs = all_objs,
                _Path2AssetObj = path_2_asset_obj,
            };
        }
    }
}
