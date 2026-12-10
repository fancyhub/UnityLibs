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
    /// 描述了 Unity的 Assets 之间的依赖关系
    /// </summary>
    public class AssetFileMap
    {
        public bool _has_error_flag = false;
        private Dictionary<string, AssetFile> _files_dict;
        private AssetFileCycleDepProcessor _cycle_dep;

        public AssetFileMap()
        {
            _files_dict = new Dictionary<string, AssetFile>();
            _cycle_dep = new AssetFileCycleDepProcessor();
        }

        public AssetFile AddObject(string path, string address_name, IAssetDependency asset_dependency)
        {
            if (string.IsNullOrEmpty(path))
                return null;

            path = path.Replace('\\', '/');

            AssetFile obj = FindObject(path);
            if (obj != null)
            {
                obj.NeedExport = true;
                obj.AddressName = address_name;
                return obj;
            }

            _cycle_dep.Clear();
            obj = _CreateAssetObject(path, _cycle_dep, asset_dependency);
            if (null == obj)
                return obj;

            obj.AddressName = address_name;
            obj.NeedExport = true;

            //把循环依赖变成一个组
            _cycle_dep.ProcessCycleDep();

            return obj;
        }

        public AssetFile FindObject(string path)
        {
            if (string.IsNullOrEmpty(path))
                return null;
            path = path.Replace('\\', '/');

            AssetFile obj_ret = null;
            _files_dict.TryGetValue(path, out obj_ret);
            return obj_ret;
        }

        public List<AssetFile> FindObjects(EAssetFileType obj_type)
        {
            List<AssetFile> ret = new List<AssetFile>();
            foreach (var p in _files_dict)
            {
                if (p.Value.FileType == obj_type)
                {
                    ret.Add(p.Value);
                }
            }
            return ret;
        }


        public IReadOnlyCollection<KeyValuePair<string, AssetFile>> GetAllFiles()
        {
            return _files_dict;
        }

        private AssetFile _CreateAssetObject(string path, AssetFileCycleDepProcessor cycle_dep, IAssetDependency asset_dependency)
        {
            var file_type = AssetFileType.GetFileType(path);
            var (guid,file_size) = asset_dependency.GetFileInfo(path,file_type);
            AssetFile ret_obj = new AssetFile(path, guid, file_type, file_size);
            {
                _files_dict.Add(path, ret_obj);
                cycle_dep.Add(ret_obj);

                if (ret_obj.FileType == EAssetFileType.none)
                {
                    BuilderLog.AssertFormat(false, "Unknow res type:{0}", path);
                }
            }


            List<string> deps_paths = asset_dependency.CollectDirectDeps(ret_obj.FilePath, ret_obj.FileType);
            foreach (string dep_path in deps_paths)
            {
                if (dep_path == null)
                {
                    string error_msg = "该对象的依赖里面包含空对象：" + path;
                    _has_error_flag = true;
                    BuilderLog.Error(error_msg);
                    continue;
                }

                //比较坑，有的时候，自己依赖自己
                if (dep_path == path)
                {
                    continue;
                }

                AssetFile dep_obj = FindObject(dep_path);
                if (dep_obj == null)
                {
                    dep_obj = _CreateAssetObject(dep_path, cycle_dep, asset_dependency);
                    if (dep_obj == null)
                    {
                        BuilderLog.Warning("依赖文件创建失败:{0} 依赖的 {1} ", path, dep_path);
                        continue;
                    }
                }
                ret_obj.AddDirectDep(dep_obj);
            }
            return ret_obj;
        }
        #region 私有类
        /// <summary>
        /// 循环依赖的处理对象
        /// </summary>
        private class AssetFileCycleDepProcessor
        {
            //当添加一个对象的时候，可能要把很多 他所依赖的object 添加进来        
            public List<AssetFile> _file_list = new List<AssetFile>(100);
            public List<AssetFile> _stack = new List<AssetFile>(20);

            public void Clear()
            {
                _file_list.Clear();
            }

            public void Add(AssetFile obj)
            {
                _file_list.Add(obj);
            }

            //把循环依赖变成一个组
            public void ProcessCycleDep()
            {
                while (true)
                {
                    _stack.Clear();
                    bool found = false;
                    foreach (var obj in _file_list)
                    {
                        bool find = _FindCycleDepFiles(obj, _stack);
                        if (find)
                        {
                            _MergeCycleFiles(_stack);
                            _stack.Clear();
                            found = true;
                            break;
                        }
                    }

                    if (!found)
                        break;
                }
            }

            private bool _FindCycleDepFiles(AssetFile file, List<AssetFile> stack)
            {
                if (stack.Contains(file))
                {
                    stack.Add(file);
                    return true;
                }

                stack.Add(file);
                foreach (var a in file.GetDirectDepFiles())
                {
                    if (_FindCycleDepFiles(a, stack))
                    {
                        return true;
                    }
                }
                stack.RemoveAt(stack.Count - 1);
                return false;
            }


            private void _MergeCycleFiles(List<AssetFile> stack)
            {
                int count = stack.Count;
                AssetFile last_file = stack[count - 1];
                int first_index = stack.IndexOf(last_file);

                BuilderLog.Assert(first_index < (count - 1));

                //从first_index 到最后一个都算是一组，相互依赖

                HashSet<AssetFile> cycle_files = new HashSet<AssetFile>();
                HashSet<AssetFile> cycle_direct_dep_files = new HashSet<AssetFile>();
                for (int i = first_index; i < count - 1; i++)
                {
                    AssetFile self_file = stack[i];

                    cycle_files.Add(self_file);

                    if (self_file.GetCycleFiles() != null)
                    {
                        foreach (AssetFile bb in self_file.GetCycleFiles())
                        {
                            cycle_files.Add(bb);
                        }
                    }

                    foreach (AssetFile bb in self_file.GetDirectDepFiles())
                    {
                        cycle_direct_dep_files.Add(bb);
                    }
                }

                //从直接依赖 set 里面移除自己
                foreach (AssetFile file in cycle_files)
                {
                    cycle_direct_dep_files.Remove(file);
                }


                foreach (AssetFile file in cycle_files)
                {
                    file.SetCycleData(cycle_files, cycle_direct_dep_files);
                }
            }
        }


        #endregion

    }

}
