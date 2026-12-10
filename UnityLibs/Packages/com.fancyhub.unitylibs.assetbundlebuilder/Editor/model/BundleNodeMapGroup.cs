/*************************************************************************************
 * Author  : cunyu.fan
 * Time    : 2021/5/17
 * Title   : 
 * Desc    : 
*************************************************************************************/

using System;
using System.Collections.Generic;
using System.Text;

namespace FH.AssetBundleBuilder.Ed
{

    internal partial class BundleNodeMap
    {
        public void BuildGroup(ABBuildContext context,IBundleSpliter spliter)
        {
            var bundleNames = BuildGroupStep1_PreProcess(_asset_obj_map);
            BuildGroupStep2_BuildTop(bundleNames);

            BuildGroupStep3_BuildOthers(bundleNames, context.BundleGroupPolicy, spliter);


            RebuildNodeDeps();
        }         
    }
}
