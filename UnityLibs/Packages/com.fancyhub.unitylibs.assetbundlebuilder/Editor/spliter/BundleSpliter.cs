/*************************************************************************************
 * Author  : cunyu.fan
 * Time    : 2021/5/17
 * Title   : 
 * Desc    : 
*************************************************************************************/

using System.Collections.Generic;


namespace FH.AssetBundleBuilder.Ed
{
    internal interface IBundleSpliter
    {
        void Split(BundleNodeMap nodeMap);
        void Split(HashSet<BundleNode> nodes);
    }     
}
