/*************************************************************************************
 * Author  : cunyu.fan
 * Time    : 2021/5/17
 * Title   : 
 * Desc    : 
*************************************************************************************/

using System;
using System.Collections.Generic;
using System.Diagnostics;

namespace FH.AssetBundleBuilder.Ed
{
    /// <summary>
    /// 代表了一个 asset group, 处理asset的循环依赖问题
    /// </summary>
    public partial class AssetGroupObj
    {
        public struct Depth
        {
            public int Min;
            public int Max;

            public static Depth Create() { return new Depth() { Min = int.MaxValue, Max = int.MinValue, }; }

            public bool SetDepth(int depth)
            {
                bool ret = false;
                if (depth < Min) { Min = depth; ret = true; }
                if (depth > Max) { Max = depth; ret = true; }
                return ret;
            }
        }
        public static int C_ID_GEN = 100000;
        public readonly int Id;
        private Depth _Depth = Depth.Create();

        private HashSet<AssetObj> _Assets;
        private List<AssetObj> _SortedAssets;
        private AssetObj _FirstAsset;

        private HashSet<AssetGroupObj> _DirectDepObjs = new();  //直接依赖
        private HashSet<AssetGroupObj> _DirectReverseDepObjs = new(); //直接被依赖的对象

        private HashSet<AssetGroupObj> _VirtualDirectDepObjs;
        private HashSet<AssetGroupObj> _VirtualDirectReverseDepObjs;


        public BundleNode BundleNode;

        // 分配状态：用于 BuildGroup 时的 dep 归属决策
        public enum EAssignState
        {
            NotAssigned, //游离的, 没有放到Bundle里面
            OwnBundle, //在bundle里面,属于强制的, 命名bundle里面的main_objs
            DepOfBundle, //在bundle的 dep_objs 里面, 是被 main_objs 依赖的
            SharedBundle, //在bundle的 main_objs 里面, 但是对应bundle的名字是匿名的
        }
        public EAssignState AssignState;
        public BundleNode DepOwner; // DepOfBundle 时记录归属的 bundle

        public AssetGroupObj(AssetObj obj)
        {
            Id = ++C_ID_GEN;
            _FirstAsset = obj;

            var cycle_obj_group = obj.GetCycleObjs();
            if (cycle_obj_group != null)
            {
                _Assets = cycle_obj_group;
            }
            else
            {
                _Assets = new HashSet<AssetObj>(1);
                _Assets.Add(obj);
            }

            if (_Assets.Count > 1)
            {
                _SortedAssets = new List<AssetObj>(_Assets);
                _SortedAssets.Sort((a, b) => StringComparer.Ordinal.Compare(a.FilePath, b.FilePath));
            }
        }

        public Depth GetDepth() => _Depth;

        public bool IsSceneObj()
        {
            return _FirstAsset.IsSceneObj();
        }

        public bool Contains(AssetObj obj)
        {
            return _Assets.Contains(obj);
        }

        public bool IsDepByOthers()
        {
            return _DirectReverseDepObjs.Count > 0;
        }

        public bool IsTopAsset()
        {
            return _DirectReverseDepObjs.Count == 0;
        }

        public string GetFirstAssetFilePath()
        {
            return _FirstAsset.FilePath;
        }

        public IReadOnlyCollection<AssetObj> GetAssets()
        {
            return _SortedAssets != null ? _SortedAssets : _Assets;
        }

        public HashSet<AssetGroupObj> GetDirectReverseDepAssets()
        {
            return _DirectReverseDepObjs;
        }

        public HashSet<AssetGroupObj> GetDirectDepAssets()
        {
            return _DirectDepObjs;
        }

        public HashSet<AssetGroupObj> GetVirtualDirectDepAssets()
        {
            if (_VirtualDirectDepObjs == null)
                return _DirectDepObjs;
            return _VirtualDirectDepObjs;
        }

        public HashSet<AssetGroupObj> GetVirtualDirectReverseDepAssets()
        {
            if (_VirtualDirectReverseDepObjs == null)
                return _DirectReverseDepObjs;
            return _VirtualDirectReverseDepObjs;
        }

        public void GetAllDepAssets(HashSet<AssetGroupObj> out_assets)
        {
            foreach (var dep in _DirectDepObjs)
            {
                if (out_assets.Add(dep))
                    dep.GetAllDepAssets(out_assets);
            }
        }

        public void GetAllVirtualDepAssets(HashSet<AssetGroupObj> out_assets)
        {
            var direct = GetVirtualDirectDepAssets();
            foreach (var dep in direct)
            {
                if (out_assets.Add(dep))
                    dep.GetAllVirtualDepAssets(out_assets);
            }
        }

        public void BreakVirtualDep(AssetGroupObj obj)
        {
            if (_VirtualDirectDepObjs == null)
            {
                _VirtualDirectDepObjs = new HashSet<AssetGroupObj>();
                foreach (var p in _DirectDepObjs)
                    _VirtualDirectDepObjs.Add(p);
            }
            _VirtualDirectDepObjs.Remove(obj);

            if (obj._VirtualDirectReverseDepObjs == null)
            {
                obj._VirtualDirectReverseDepObjs = new HashSet<AssetGroupObj>();
                foreach (var p in obj._DirectReverseDepObjs)
                {
                    obj._VirtualDirectReverseDepObjs.Add(p);
                }
            }
            obj._VirtualDirectReverseDepObjs.Remove(this);
        }

        public override int GetHashCode()
        {
            return Id;
        }

        public void AddDep(AssetGroupObj obj)
        {
            if (obj == this)
                return;

            _DirectDepObjs.Add(obj);
            obj._DirectReverseDepObjs.Add(this);
        }


        public void CalcDepth()
        {
            if (_DirectReverseDepObjs.Count != 0)
                return;
            _Depth.SetDepth(0);

            foreach (var p in _DirectDepObjs)
            {
                p._SetChildDepth(0 + 1);
            }
        }

        private void _SetChildDepth(int depth)
        {
            if (!_Depth.SetDepth(depth))
                return;

            foreach (var p in _DirectDepObjs)
            {
                p._SetChildDepth(depth + 1);
            }
        }
    }
}
