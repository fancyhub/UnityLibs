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
    public sealed class UnityShaderDependencyUtil
    {
        private Dictionary<string, List<string>> _ShaderDeps;
        
        public UnityShaderDependencyUtil()
        {
            var config = ShaderDBAsset.Load();
            if (config == null)
                _ShaderDeps = new Dictionary<string, List<string>>();
            else
                _ShaderDeps = config.EdGetShaderMaterialDict();             
        }

        public void Process(string asset_path, List<string> dep_list)
        {
            _ShaderDeps.TryGetValue(asset_path, out var list);
            if (list != null)
                dep_list.AddRange(list);
        }
    }
}
