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
    /// 代表了一个 asset file
    /// </summary>
    public class AssetFile
    {
        public static int C_ID_GEN = 100000;
        private readonly int Id;
        public readonly string FilePath = null;
        public readonly string GUID = null;
        public readonly EAssetFileType FileType;
        public readonly long FileSize; //预估的

        public bool NeedExport = false;
        public string AddressName = null;

        public string NamedBundleName = null;//指定了BundleName

        //这个里面是循环依赖的objs
        //如果该对象和某些对象是循环依赖，这个属性，就会共享，包含这一组循环依赖的所有对象
        //_CycleFiles 和 _CycleDirectDepFiles 是在这些对象里面共享的
        private HashSet<AssetFile> _CycleFiles; //如果a-b-c 循环依赖了,  这里面就是 abc
        private HashSet<AssetFile> _CycleDirectDepFiles; //这里面包含了 _CycleFiles 里面所有的 _OrigDirectDepFiles, 不包括 _CycleFiles本身

        private HashSet<AssetFile> _OrigDirectDepFiles = new HashSet<AssetFile>(); //本身的直接依赖

        public AssetFile(string path, string guid, EAssetFileType file_type, long fileSize)
        {
            FilePath = path;
            GUID = guid;
            Id = ++C_ID_GEN;
            FileType = file_type;
            FileSize = fileSize;
        }

        public bool IsScene() { return FileType == EAssetFileType.scene; }


        public HashSet<AssetFile> GetCycleFiles()
        {
            return _CycleFiles;
        }

        public HashSet<AssetFile> GetDirectDepFiles()
        {
            if (_CycleDirectDepFiles == null)
                return _OrigDirectDepFiles;
            else
                return _CycleDirectDepFiles;
        }

        public void SetCycleData(HashSet<AssetFile> cycleFiles, HashSet<AssetFile> cycleDirectFiles)
        {
            _CycleFiles = cycleFiles;
            _CycleDirectDepFiles = cycleDirectFiles;
        }

        public void AddDirectDep(AssetFile file)
        {
            _OrigDirectDepFiles.Add(file);
        }

        public override int GetHashCode()
        {
            return Id;
        }

        public override string ToString()
        {
            return FilePath;
        }

        public static readonly IComparer<AssetFile> Comparer = new ComparerImpl();

        private class ComparerImpl : IComparer<AssetFile>
        {
            public int Compare(AssetFile x, AssetFile y)
            {
                return StringComparer.Ordinal.Compare(x.FilePath, y.FilePath);
            }
        }
    }
}
