/*************************************************************************************
 * Author  : cunyu.fan
 * Time    : 2023/12/18
 * Title   : 
 * Desc    : 
*************************************************************************************/

using System;
using UnityEditor;

namespace FH.AssetBundleBuilder.Ed
{
    /// <summary>
    /// 预处理
    /// </summary>
    public class PreBuild_AssetInput : BuilderPreBuild
    {
        public EBuildPipelineMask Pipeline = EBuildPipelineMask.Normal;
        public AssetInput Config;
        
        public override void OnPreBuild(ABBuildContext context)
        {
            if (Config == null)
                return;
            if (!context.IsSuit(Pipeline))
                return;
            Config.OnPreBuild(context);            
        }
    }
}
