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
    public class BundleRuler_AssetType : BuilderBundleRuler, IBundleRuler
    {
        public string BundleName;

        public List<EAssetFileType> AssetTypes = new List<EAssetFileType>();

        private HashSet<EAssetFileType> _HashAssetTypes;

        public string GetBundleName(ABBuildContext context, string asset_path, EAssetFileType asset_type, bool need_export)
        {
            if (_HashAssetTypes.Contains(asset_type))
                return BundleName;

            return null;
        }

        public override IBundleRuler GetBundleRuler(ABBuildContext context)
        {
            if (_HashAssetTypes == null)
                _HashAssetTypes = new HashSet<EAssetFileType>();
            _HashAssetTypes.Clear();
            foreach (var p in AssetTypes)
                _HashAssetTypes.Add(p);
            return this;
        }
    }
}
