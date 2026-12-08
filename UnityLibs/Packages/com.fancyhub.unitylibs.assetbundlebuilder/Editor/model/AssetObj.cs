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
    /// 代表了一个 asset
    /// </summary>
    public class AssetObj
    {
        public static int C_ID_GEN = 100000;
        private readonly int Id;
        public readonly string FilePath = null;
        public readonly string GUID = null;
        public readonly EAssetObjType AssetType;

        public bool NeedExport = false;
        public string AddressName = null;

        public string NamedBundleName = null;//指定了BundleName

        //这个里面是循环依赖的objs
        //如果该对象和某些对象是循环依赖，这个属性，就会共享，包含这一组循环依赖的所有对象
        //_CycleObjs 和 _CycleDirectDepObjs 是在这些对象里面共享的
        private HashSet<AssetObj> _CycleObjs; //如果a-b-c 循环依赖了,  这里面就是 abc
        private HashSet<AssetObj> _CycleDirectDepObjs; //这里面包含了_CycleObjs里面所有的_DirectDepObjs, 不包括 _CycleObjs

        private HashSet<AssetObj> _OrigDirectDepObjs = new HashSet<AssetObj>(); //本身的直接依赖

        public AssetObj(string path, string guid)
        {
            FilePath = path;
            GUID = guid;
            Id = ++C_ID_GEN;
            AssetType = AssetObjType.GetObjType(path);
        }

        public bool IsSceneObj() { return AssetType == EAssetObjType.scene; }


        public HashSet<AssetObj> GetCycleObjs()
        {
            return _CycleObjs;
        }

        public HashSet<AssetObj> GetDirectDepObjs()
        {
            if (_CycleDirectDepObjs == null)
                return _OrigDirectDepObjs;
            else
                return _CycleDirectDepObjs;
        }

        public void SetCycleObjs(HashSet<AssetObj> cycleObjs, HashSet<AssetObj> cycleDirectObjs)
        {
            _CycleObjs = cycleObjs;
            _CycleDirectDepObjs = cycleDirectObjs;
        }

        public void AddDirectDep(AssetObj obj)
        {
            _OrigDirectDepObjs.Add(obj);
        }

        public override int GetHashCode()
        {
            return Id;
        }

        public override string ToString()
        {
            return FilePath;
        }
    }
}
