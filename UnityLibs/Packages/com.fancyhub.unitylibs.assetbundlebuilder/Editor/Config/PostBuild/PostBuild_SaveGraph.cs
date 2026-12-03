/*************************************************************************************
 * Author  : cunyu.fan
 * Time    : 2023/12/18
 * Title   : 
 * Desc    : 
*************************************************************************************/

using System;

namespace FH.AssetBundleBuilder.Ed
{
    /// <summary>
    /// 后处理, 保存 manifest 到graph文件格式
    /// </summary>
    public class PostBuild_SaveGraph : BuilderPostBuild
    {
        public override void OnPostBuild(ABBuildContext context)
        {
            switch(context.Pipeline)
            {
                case EBuildPipeline.Normal:
                    context.AssetGraph.SaveToDir(context.OutputDir, AssetGraph.CDefaultName);
                    break;

                case EBuildPipeline.Fake:
                    context.AssetGraph.SaveToDir(context.OutputDir, "graph_fake.json");
                    break;

                case EBuildPipeline.Simulate:
                    context.AssetGraph.SaveToDir(context.OutputDir, "graph_simulate.json");
                    break;
            }
        }
    }
}
