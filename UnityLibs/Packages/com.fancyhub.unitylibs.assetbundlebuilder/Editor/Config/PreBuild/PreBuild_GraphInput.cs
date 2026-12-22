/*************************************************************************************
 * Author  : cunyu.fan
 * Time    : 2023/12/18
 * Title   : 
 * Desc    : 
*************************************************************************************/

using System;
using UnityEngine;
using UnityEditor;

namespace FH.AssetBundleBuilder.Ed
{
    /// <summary>
    /// 预处理, 打印log
    /// </summary>
    public class PreBuild_GraphInput : BuilderPreBuild
    {
        public EBuildPipelineMask Pipeline = EBuildPipelineMask.Simulate;
        public string GraphPath = "ProjTemp/BuildRes/Output/{Target}/graph.json";
        public override void OnPreBuild(ABBuildContext context)
        {
            if (!context.IsSuit(Pipeline))
                return;

            var file_path = GraphPath.Replace("{Target}", context.Target.Ext2DirName());

            var graph = AssetGraph.LoadFromFile(file_path);
            context.UserData.Set(BuildContextUserDataDefine.AssetGraphInput, graph);
            Debug.Log($"Load Graph.json from {file_path}");
        }
    }
}
