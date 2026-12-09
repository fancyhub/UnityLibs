/*************************************************************************************
 * Author  : cunyu.fan
 * Time    : 2021/5/17
 * Title   : 
 * Desc    : 
*************************************************************************************/

using System.Collections.Generic;
using System.Text;

namespace FH.AssetBundleBuilder.Ed
{
    //Step 1
    internal partial class BundleNodeMap
    {
        public class BundleNameDict : Dictionary<AssetObj, string>
        {

        }
        public static BundleNameDict BuildGroupStep1_PreProcess(AssetObjMap asset_group_obj_map)
        {
            return BundleNamePreprocessor.PreProcess(asset_group_obj_map);
        }

        private static class BundleNamePreprocessor
        {
            public static BundleNameDict PreProcess(AssetObjMap asset_obj_map)
            {
                bool fatal_error = false; //这个不可忽略
                bool normal_error = false; //这个可以忽略
                BundleNameDict ret = new BundleNameDict();

                Dictionary<string, AssetObj> scene_bundles = new Dictionary<string, AssetObj>();

                //先处理场景资源
                foreach (AssetObj asset_obj in asset_obj_map.GetAllAssetObjs())
                {
                    if (!asset_obj.IsScene())
                        continue;
                    string bundle_name = _GetAssetGroupObjName(ref normal_error, asset_obj);
                    if (bundle_name == null)
                    {
                        fatal_error = true;
                        {
                            _Sb.Clear();
                            _Sb.Append("FatalError: scene asset hasn't bundle name, ");
                            _Sb.AppendLine(asset_obj.keyFilePath);
                            _Sb.AppendLine();
                            string msg = _Sb.ToString();
                            BuilderLog.Error(msg);
                        }
                        continue;
                    }

                    ret.Add(asset_obj, bundle_name);
                    scene_bundles[bundle_name] = asset_obj;

                }

                //处理非场景资源
                foreach (AssetObj asset_group_obj in asset_obj_map.GetAllAssetObjs())
                {
                    if (asset_group_obj.IsScene())
                        continue;
                    string bundle_name = _GetAssetGroupObjName(ref normal_error, asset_group_obj);
                    if (bundle_name == null)
                    {
                        if (!asset_group_obj.IsTopAsset())
                            continue;

                        fatal_error = true;

                        {
                            _Sb.Clear();
                            _Sb.AppendLine("FatalError: asset hasn't bundle name and is not be dep by others");
                            foreach (var p in asset_group_obj.GetFiles())
                            {
                                _Sb.Append('\t');
                                _Sb.AppendLine(p.FilePath);
                            }
                            _Sb.AppendLine();
                            string msg = _Sb.ToString();
                            BuilderLog.Error(msg);
                        }
                    }

                    if (!scene_bundles.TryGetValue(bundle_name, out var scene_asset))
                    {
                        ret.Add(asset_group_obj, bundle_name);
                        continue;
                    }

                    bool is_dep_by_others = asset_group_obj.IsDepByOthers();
                    if (is_dep_by_others)
                        normal_error = true;
                    else
                        fatal_error = true;

                    {
                        _Sb.Clear();
                        if (!is_dep_by_others)
                            _Sb.Append("FatalError: asset is in scene bundle: ");
                        else
                            _Sb.Append("asset is in scene bundle, these assets will not be in the bundle: ");
                        _Sb.AppendLine(bundle_name);
                        foreach (var p in asset_group_obj.GetFiles())
                        {
                            _Sb.Append('\t');
                            _Sb.AppendLine(p.FilePath);
                        }
                        foreach (var p in scene_asset.GetFiles())
                        {
                            _Sb.Append('\t');
                            _Sb.AppendLine(p.FilePath);
                        }
                        _Sb.AppendLine();
                        string msg = _Sb.ToString();
                        BuilderLog.Error(msg);
                    }
                }


                if (fatal_error)
                {
                    throw new UnityEditor.Build.BuildFailedException($"fatal error occurred when collectting bundle names");
                }

                return ret;
            }

            private static StringBuilder _Sb = new StringBuilder();
            private static string _GetAssetGroupObjName(ref bool error, AssetObj asset_group_obj)
            {
                string bundle_name = null;
                foreach (AssetFile asset in asset_group_obj.GetFiles())
                {
                    if (asset.NamedBundleName == null)
                        continue;

                    if (bundle_name == null)
                    {
                        bundle_name = asset.NamedBundleName;
                    }
                    else if (bundle_name != asset.NamedBundleName)
                    {
                        error = true;
                        {
                            _Sb.Clear();
                            _Sb.AppendLine("cycle assets can't be in different bundles");
                            foreach (var p in asset_group_obj.GetFiles())
                            {
                                _Sb.Append("\t[");
                                _Sb.Append(p.NamedBundleName);
                                _Sb.Append("] ");
                                _Sb.AppendLine(p.FilePath);
                            }
                            _Sb.AppendLine();
                            string msg = _Sb.ToString();
                            BuilderLog.Error(msg);
                        }
                        break;
                    }
                }

                return bundle_name;
            }

        }
    }
}
