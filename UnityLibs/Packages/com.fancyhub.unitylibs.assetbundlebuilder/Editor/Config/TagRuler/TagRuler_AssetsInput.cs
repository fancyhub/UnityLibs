/*************************************************************************************
 * Author  : cunyu.fan
 * Time    : 2023/12/26
 * Title   : 
 * Desc    : 
*************************************************************************************/

using System;
using System.Collections.Generic;

namespace FH.AssetBundleBuilder.Ed
{
    /// <summary>
    /// 根据配置来确定该包所对应的tags
    /// </summary>
    public class TagRuler_AssetsInput : BuilderTagRuler
    {
        public AssetInput Config;

        public override ITagRuler GetTagRuler(ABBuildContext context)
        {
            if (Config == null)
                return null;
            return Config;
        }
       
    }
}
