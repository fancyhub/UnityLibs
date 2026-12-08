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

    public partial class BundleNodeMap
    {
        public void BuildGroup(ABBuildContext context)
        {
            var bundleNames = BuildGroupStep1_PreProcess(_asset_group_obj_map);
            BuildGroupStep2_BuildTop(bundleNames);

            IBundleSpliter spliter = _CreateSpliter(context);
            BuildGroupStep3_BuildOthers(bundleNames, context.BundleGroupPolicy, spliter);


            RebuildNodeDeps();
        }

        private static IBundleSpliter _CreateSpliter(ABBuildContext context)
        {
            IBundleSpliter spliter = new BundleSpliter_Greed();
            switch (context.BundleSplitPolicy)
            {
                case EBundleSplitPolicy.Pure:
                    spliter = new BundleSpliter_Pure();
                    break;
            }
            return spliter;
        }         
    }
}
