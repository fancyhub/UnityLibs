/*************************************************************************************
 * Author  : cunyu.fan
 * Time    : 2023/12/14
 * Title   : 
 * Desc    : 
*************************************************************************************/

using System;
using System.Collections.Generic;
using UnityEngine;

namespace FH.AssetBundleBuilder.Ed
{
    /// <summary>
    /// graph
    /// </summary>
    public class AssetCollector_Graph : BuilderAssetCollector, IAssetCollector
    {
        public EBuildPipelineMask Pipeline = EBuildPipelineMask.Simulate;
        private AssetGraph _graph;
        public override IAssetCollector GetAssetCollector(ABBuildContext context)
        {
            if (!context.IsSuit(Pipeline))
                return null;
            _graph = context.UserData.Get<AssetGraph>(BuildContextUserDataDefine.AssetGraphInput);
            return this;
        }

        public List<(string path, string address)> GetAllAssets(ABBuildContext context)
        {
            List<(string path, string address)> ret = new List<(string path, string address)>();            
            foreach (var asset in _graph.Assets)
            {
                if (asset.Export)
                    ret.Add((asset.Path, asset.Address));
            }

            return ret;
        }
    }
}
