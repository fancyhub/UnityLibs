/*************************************************************************************
 * Author  : cunyu.fan
 * Time    : 2023/12/26
 * Title   : 
 * Desc    : 
*************************************************************************************/

using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;

namespace FH.AssetBundleBuilder.Ed
{
    /// <summary>
    /// 通过配置来确定asset所在的报名
    /// </summary>
    public class BundleRuler_AssetsInputConfig : BuilderBundleRuler, IBundleRuler
    {
        public AssetsInputConfig Config;

        public override IBundleRuler GetBundleRuler(ABBuildContext context)
        {
            if (Config == null)
                return null;
            Config.BuildCache(context.StartTime);
            return this;
        }

        public string GetBundleName(ABBuildContext context, string asset_path, EAssetObjType asset_type, bool need_export)
        {
            if (Config == null)
                return null;

            return Config.GetBundleName(asset_path);
        }
    }
}
