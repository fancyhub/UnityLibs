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
    internal partial class AssetObj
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
        public readonly long FileSize;
        private Depth _Depth = Depth.Create();

        private List<AssetFile> _Files;

        private HashSet<AssetObj> _DirectDepObjs = new();  //直接依赖
        private HashSet<AssetObj> _DirectReverseDepObjs = new(); //直接被依赖的对象

        private HashSet<AssetObj> _VirtualDirectDepObjs;
        private HashSet<AssetObj> _VirtualDirectReverseDepObjs;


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

        public AssetObj(AssetFile file)
        {
            Id = ++C_ID_GEN;

            var cycle_files = file.GetCycleFiles();
            if (cycle_files != null)
            {
                _Files = new List<AssetFile>(cycle_files.Count);
                FileSize = 0;
                foreach (var p in cycle_files)
                {
                    _Files.Add(p);
                    FileSize += p.FileSize;
                }
                _Files.Sort(AssetFile.Comparer);

            }
            else
            {
                _Files = new List<AssetFile>(1);
                _Files.Add(file);
                FileSize = file.FileSize;
            }
        }

        public Depth GetDepth() => _Depth;

        public bool IsScene()
        {
            return _Files[0].IsScene();
        }

        public bool Contains(AssetFile obj)
        {
            return _Files.Contains(obj);
        }

        public bool IsDepByOthers()
        {
            return _DirectReverseDepObjs.Count > 0;
        }

        public bool IsTopAsset()
        {
            return _DirectReverseDepObjs.Count == 0;
        }

        public string keyFilePath => _Files[0].FilePath;


        public IReadOnlyList<AssetFile> GetFiles()
        {
            return _Files;
        }

        public HashSet<AssetObj> GetDirectReverseDepAssets()
        {
            return _DirectReverseDepObjs;
        }

        public HashSet<AssetObj> GetDirectDepAssets()
        {
            return _DirectDepObjs;
        }

        public HashSet<AssetObj> GetVirtualDirectDepAssets()
        {
            if (_VirtualDirectDepObjs == null)
                return _DirectDepObjs;
            return _VirtualDirectDepObjs;
        }

        public HashSet<AssetObj> GetVirtualDirectReverseDepAssets()
        {
            if (_VirtualDirectReverseDepObjs == null)
                return _DirectReverseDepObjs;
            return _VirtualDirectReverseDepObjs;
        }

        public void GetAllDepAssets(HashSet<AssetObj> out_assets)
        {
            foreach (var dep in _DirectDepObjs)
            {
                if (out_assets.Add(dep))
                    dep.GetAllDepAssets(out_assets);
            }
        }

        public void GetAllVirtualDepAssets(HashSet<AssetObj> out_assets)
        {
            var direct = GetVirtualDirectDepAssets();
            foreach (var dep in direct)
            {
                if (out_assets.Add(dep))
                    dep.GetAllVirtualDepAssets(out_assets);
            }
        }

        public void BreakVirtualDep(AssetObj obj)
        {
            if (_VirtualDirectDepObjs == null)
            {
                _VirtualDirectDepObjs = new HashSet<AssetObj>();
                foreach (var p in _DirectDepObjs)
                    _VirtualDirectDepObjs.Add(p);
            }
            _VirtualDirectDepObjs.Remove(obj);

            if (obj._VirtualDirectReverseDepObjs == null)
            {
                obj._VirtualDirectReverseDepObjs = new HashSet<AssetObj>();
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

        public void AddDep(AssetObj obj)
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


        public static readonly IComparer<AssetObj> Comparer = new ComparerImpl();

        private class ComparerImpl : IComparer<AssetObj>
        {
            public int Compare(AssetObj x, AssetObj y)
            {
                return StringComparer.Ordinal.Compare(x.keyFilePath, y.keyFilePath);
            }
        }
    }
}
