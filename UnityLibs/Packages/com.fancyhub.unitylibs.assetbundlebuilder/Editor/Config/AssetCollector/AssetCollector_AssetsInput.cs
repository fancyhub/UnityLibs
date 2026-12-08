/*************************************************************************************
 * Author  : cunyu.fan
 * Time    : 2023/12/26
 * Title   : 
 * Desc    : 
*************************************************************************************/

using System;
using System.Collections.Generic;
using UnityEngine;

namespace FH.AssetBundleBuilder.Ed
{
    /// <summary>
    /// 收集器, 通过 AssetInputConfig 来收集资源
    /// </summary>
    public class AssetCollector_AssetsInput : BuilderAssetCollector
    {
        public AssetInput Config;
        public EBuildPipelineMask BuildPipeline = EBuildPipelineMask.Normal | EBuildPipelineMask.Simulate;

        public override IAssetCollector GetAssetCollector(ABBuildContext context)
        {
            if (!context.IsSuit(BuildPipeline))
                return null;
            if (Config == null)
                return null;

            return Config;
        }
    }
}
