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
    public class BundleRuler_AssetsInput : BuilderBundleRuler
    {
        public AssetInput Config;

        public override IBundleRuler GetBundleRuler(ABBuildContext context)
        {
            if (Config == null)
                return null;
            return Config;
        }        
    }
}
