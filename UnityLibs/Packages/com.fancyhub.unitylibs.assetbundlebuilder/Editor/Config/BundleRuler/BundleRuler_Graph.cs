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
    public class BundleRuler_Graph : BuilderBundleRuler, IBundleRuler
    {
        public EBuildPipelineMask Pipeline = EBuildPipelineMask.Simulate;


        public override IBundleRuler GetBundleRuler(ABBuildContext context)
        {
            if (!context.IsSuit(Pipeline))
                return null;
            return this;
        }

        public string GetBundleName(ABBuildContext context, string asset_path, EAssetFileType asset_type, bool need_export)
        {
            var asset = context.AssetGraphInput.FindAsset(asset_path);
            if (asset == null)
                return null;
            return asset.BundleName;
        }
    }
}
