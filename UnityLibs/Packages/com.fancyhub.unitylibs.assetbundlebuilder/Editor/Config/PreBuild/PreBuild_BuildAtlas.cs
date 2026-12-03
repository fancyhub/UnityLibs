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
    public class PreBuild_BuildAtlas: BuilderPreBuild
    {
        public EBuildPipelineMask BuildPipeline = EBuildPipelineMask.Normal;
        public override void OnPreBuild(ABBuildContext context)
        {
            if (!context.IsSuit(BuildPipeline))
                return;

            UnityEditor.U2D.SpriteAtlasUtility.PackAllAtlases(context.Target);
        }
    }
}
