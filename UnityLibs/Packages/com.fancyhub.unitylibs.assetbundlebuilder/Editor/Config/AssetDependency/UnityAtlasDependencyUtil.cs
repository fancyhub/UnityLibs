/*************************************************************************************
 * Author  : cunyu.fan
 * Time    : 2023/12/14
 * Title   : 
 * Desc    : 
*************************************************************************************/

using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.U2D;
using UnityEditor;
using UnityEditor.U2D;

namespace FH.AssetBundleBuilder.Ed
{
    /// <summary>
    /// 解决 SpriteLoader的问题, 让Sprite 反向依赖Atlas
    /// 这样 加载 Sprite所在的bundle的时候, 也需要加载对应的Atlas的bundle, 当所有依赖atlas的bundle卸载之后, 对应的atlas也会自动卸载
    /// </summary>
    public sealed class UnityAtlasDependencyUtil
    {
        private class InnerData
        {
            public Dictionary<string, string> Sprite2Atlas = new Dictionary<string, string>();
            public Dictionary<string, bool> AllAtlas = new(); //Key 是路径, value: 是是否为强图集
            public Dictionary<string, List<string>> Atlas2VariantAtlas = new Dictionary<string, List<string>>();

            public void Clear()
            {
                Sprite2Atlas.Clear();
                AllAtlas.Clear();
                Atlas2VariantAtlas.Clear();
            }
        }

        private InnerData _InnerData = new InnerData();

        private HashSet<string> _temp_set = new HashSet<string>();

        public void BuildCache(string[] atlasDirs)
        {
            _InnerData.Clear();
            string[] all_atlas_guids = AssetDatabase.FindAssets("t:SpriteAtlas", atlasDirs);
            bool succ = true;

            foreach (var p in all_atlas_guids)
            {
                string atlas_path = AssetDatabase.GUIDToAssetPath(p);
                SpriteAtlas atlas = AssetDatabase.LoadAssetAtPath<SpriteAtlas>(atlas_path);
                _InnerData.AllAtlas.Add(atlas_path, atlas.IsIncludeInBuild());
                if (!atlas.isVariant)
                {
                    _Build_ProcessMainAtlas(ref succ, _InnerData, atlas, atlas_path);
                }
                else
                {
                    _Build_ProcessVariantAtlas(_InnerData, atlas, atlas_path);
                }
            }

            if (!succ)
            {
                throw new UnityEditor.Build.BuildFailedException("获取Atlas和Sprite关系的时候出错, 应该有Sprite 被多个Atlas包含");
            }
        }

        /// <summary>        
        /// public string[] GetDependenciesDirecty(string pathName)
        /// {
        ///     if(AtlasDependencyUtil.TryGetDependenciesDirect(pathName,out var ret)) return ret;
        ///     return AssetDatabase.GetDependencies(pathName, false);
        /// }
        /// </summary>
        public bool TryGetDependenciesDirect(string asset_path, out string[] dependencies)
        {
            dependencies = Array.Empty<string>();
            //如果 本身是atlas, 要断开atlas对sprite的依赖
            if (_InnerData.AllAtlas.ContainsKey(asset_path))
            {
                return true;
            }
            _temp_set.Clear();
            if (!_Process_GetSpriteDependency(_InnerData, asset_path, _temp_set))
                return false;
            
            {
                dependencies = new string[_temp_set.Count];
                int index = 0;
                foreach (var p in _temp_set)
                {
                    dependencies[index++] = p;
                }
                return true;
            }
        }



        /// <summary>
        /// 用来处理Atlas的依赖关系, 传递的参数, 都是 调用 AssetDatabase
        /// public string[] GetDependencies(string pathName, bool recursive)
        /// {        
        ///     return AtlasDependencyUtil.ProcessDependency(pathName, recursive, AssetDatabase.GetDependencies(pathName, recursive));
        /// }
        /// </summary>
        public string[] ProcessDependency(string asset_path, bool recursive, string[] dependend_asset_paths)
        {
            //如果 本身是atlas, 要断开atlas对sprite的依赖
            if (_InnerData.AllAtlas.ContainsKey(asset_path))
                return Array.Empty<string>();

            _temp_set.Clear();

            //获取sprite的依赖
            {
                _Process_GetSpriteDependency(_InnerData, asset_path, _temp_set);

                if (dependend_asset_paths != null && dependend_asset_paths.Length > 0)
                {
                    if (recursive) //如果是获取递归依赖的, 就要处理所有的依赖文件
                    {
                        foreach (var dep_asset in dependend_asset_paths)
                        {
                            _Process_GetSpriteDependency(_InnerData, dep_asset, _temp_set);

                            if (_InnerData.AllAtlas.ContainsKey(dep_asset))
                            {
                                Debug.LogError($"{asset_path} 强依赖了 atlas {dep_asset}, 可能会有错误");
                            }
                        }
                    }
                    else //如果不是非递归产生的依赖, asset_path 本身又不是sprite, 产生对atlas的依赖是合理的, 不需要处理
                    {
                        //foreach (var dep_asset in dependend_asset_paths)
                        //{
                        //    if (_InnerData.AllAtlas.Contains(dep_asset))
                        //    {
                        //        Debug.LogError($"{asset_path} 强依赖了 atlas {dep_asset}, 可能会有错误");
                        //    }
                        //}
                    }
                }
            }

            //如果没有修改, 直接返回原结果
            if (_temp_set.Count == 0)
                return dependend_asset_paths;

            //把原来的依赖再加回去
            if (dependend_asset_paths != null && dependend_asset_paths.Length > 0)
            {
                foreach (var p in dependend_asset_paths)
                {
                    _temp_set.Add(p);
                }
            }

            {
                string[] ret = new string[_temp_set.Count];
                int index = 0;
                foreach (var p in _temp_set)
                {
                    ret[index++] = p;
                }
                return ret;
            }
        }

        private static bool _Process_GetSpriteDependency(InnerData inner_data, string sprite_path, HashSet<string> temp_out)
        {
            //main_atlas ==null 说明是弱引用, 不要变成强依赖, 因为可能是通过别的方式来加载的
            if (!inner_data.Sprite2Atlas.TryGetValue(sprite_path, out var main_atlas))
                return false;

            if (inner_data.AllAtlas[main_atlas])
                temp_out.Add(main_atlas);

            if (inner_data.Atlas2VariantAtlas.TryGetValue(main_atlas, out var variant_atlas) && variant_atlas != null)
            {
                foreach (var variant_atla in variant_atlas)
                {
                    if (inner_data.AllAtlas[variant_atla])
                        temp_out.Add(variant_atla);
                }
            }

            return true;
        }

        private static void _Build_ProcessMainAtlas(ref bool succ, InnerData inner_data, SpriteAtlas atlas, string atlas_path)
        {
            var sprites = AssetDatabase.GetDependencies(atlas_path, false);
            foreach (var sprite_path in sprites)
            {
                //Debug.Log($"{atlas_path} dep {sprite_path}");
                if (inner_data.Sprite2Atlas.TryAdd(sprite_path, atlas_path))
                    continue;

                if (inner_data.Sprite2Atlas.TryGetValue(sprite_path, out var old_atlas_path))
                {
                    if (old_atlas_path == atlas_path)
                        continue;

                    succ = false;
                    Debug.LogError($"Sprite {sprite_path} 被多个Atlas包含 \n{old_atlas_path}\n{atlas_path}\n");
                }
            }
        }


        private static void _Build_ProcessVariantAtlas(InnerData inner_data, SpriteAtlas variant_atlas, string variant_atlas_path)
        {
            SpriteAtlas main_atlas = variant_atlas.GetMasterAtlas();
            if (main_atlas == null)
                return;

            string main_atlas_path = AssetDatabase.GetAssetPath(main_atlas);
            inner_data.Atlas2VariantAtlas.TryGetValue(main_atlas_path, out var list);
            if (list == null)
            {
                list = new List<string>();
                inner_data.Atlas2VariantAtlas.Add(main_atlas_path, list);
            }

            list.Add(variant_atlas_path);
        }
    }
}
