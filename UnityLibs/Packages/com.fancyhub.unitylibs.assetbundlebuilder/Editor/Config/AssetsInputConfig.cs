/*************************************************************************************
 * Author  : cunyu.fan
 * Time    : 2023/12/26
 * Title   : 
 * Desc    : 
*************************************************************************************/


using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace FH.AssetBundleBuilder.Ed
{

    [CreateAssetMenu(fileName = "AssetsInputConfig", menuName = "fancyhub/AssetsInputConfig")]
    [Serializable]
    public sealed class AssetsInputConfig : AssetInput
    {
        public enum EAddressMode
        {
            None,
            FullPath,
            FileNameWithoutExt,
        }

        [Serializable]
        public sealed class Item
        {
            public AssetPath<UnityEngine.Object> Asset;
            public string SearchPattern = "*.*";
            public EAddressMode AddressMode;
            public string BundleName;
            public string Tags;


            public string[] GetTagArray()
            {
                if (string.IsNullOrEmpty(Tags))
                    return System.Array.Empty<string>();

                string[] temps = Tags.Split(';', StringSplitOptions.RemoveEmptyEntries);
                for (int i = 0; i < temps.Length; i++)
                    temps[i] = temps[i].Trim().ToLower();
                return temps;
            }
        }

        public List<Item> Items = new List<Item>();

        protected override List<CacheItem> BuildCache()
        {
            List<CacheItem> ret = new();
            foreach (var p in Items)
            {
                if (string.IsNullOrEmpty(p.Asset.Path))
                    continue;

                string[] tags = p.GetTagArray();

                if (System.IO.File.Exists(p.Asset.Path))
                {
                    ret.Add(new CacheItem()
                    {
                        Path = p.Asset.Path,
                        AddressName = _GetAddressName(p.Asset.Path, p.AddressMode),
                        Tags = tags,
                        BundleName = p.BundleName,
                    });
                }
                else if (System.IO.Directory.Exists(p.Asset.Path))
                {
                    foreach (var file in System.IO.Directory.GetFiles(p.Asset.Path, p.SearchPattern, System.IO.SearchOption.AllDirectories))
                    {
                        if (file.EndsWith(".meta"))
                            continue;

                        string path = file.Replace('\\', '/');
                        ret.Add(new CacheItem()
                        {
                            Path = path,
                            AddressName = _GetAddressName(path, p.AddressMode),
                            Tags = tags,
                            BundleName = p.BundleName,
                        });
                    }
                }
                else
                    continue;
            }
            return ret;
        }

        private static string _GetAddressName(string path, EAddressMode mode)
        {
            switch (mode)
            {
                case EAddressMode.FileNameWithoutExt:
                    return System.IO.Path.GetFileNameWithoutExtension(path);
                case EAddressMode.None:
                    return null;
                case EAddressMode.FullPath:
                    return null; //就说明不覆盖, unity会使用全路径的
                default:
                    return null;
            }
        }

    }
}
