/*************************************************************************************
 * Author  : cunyu.fan
 * Time    : 2023/12/14
 * Title   : 
 * Desc    : 
*************************************************************************************/

using System;
using System.Collections.Generic;

namespace FH.AssetBundleBuilder.Ed
{
    /// <summary>
    /// 
    /// </summary>
    public class BundleRuler_Shader : BuilderBundleRuler, IBundleRuler
    {
        public string BundleName;

        public bool IncludeShaderVariantCollection;

        public override IBundleRuler GetBundleRuler(ABBuildContext context)
        {
            return this;
        }

        public string GetBundleName(ABBuildContext context, string asset_path, EAssetFileType asset_type, bool need_export)
        {
            if (asset_type == EAssetFileType.shader)
                return BundleName;

            if (asset_type == EAssetFileType.shader_var_collection && IncludeShaderVariantCollection)
                return BundleName;

            return null;
        }
    }
}
