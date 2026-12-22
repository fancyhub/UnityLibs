/*************************************************************************************
 * Author  : cunyu.fan
 * Time    : 2023/12/12
 * Title   : 
 * Desc    : 
*************************************************************************************/

using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;

namespace FH.AssetBundleBuilder.Ed
{
    [InitializeOnLoad]
    public static class BuildPlayerOutputHooker
    {
        private const string DefaultAppFolder = "ProjTemp/BuildPlayer/";

        static BuildPlayerOutputHooker()
        {
            BuildPlayerWindow.RegisterGetBuildPlayerOptionsHandler(OnGetBuildPlayerOptions);
        }

        private static BuildPlayerOptions OnGetBuildPlayerOptions(BuildPlayerOptions options)
        {            
            BuildTarget target = EditorUserBuildSettings.activeBuildTarget;            

            string outputDir = Path.Combine(DefaultAppFolder, target.Ext2DirName());
            string defaultDir = Path.GetFullPath(outputDir);
            if (!Directory.Exists(defaultDir))
                Directory.CreateDirectory(defaultDir);

            string defaultLocation = GetDefaultBuildLocation(target, defaultDir);
            EditorUserBuildSettings.SetBuildLocation(target, defaultLocation);

            // 走回 Unity 默认逻辑（会弹出保存框，并自动定位到上面设置的 defaultDir）
            return BuildPlayerWindow.DefaultBuildMethods.GetBuildPlayerOptions(options);
        }

        private static string GetDefaultBuildLocation(BuildTarget target, string defaultDir)
        {
            string productName = string.IsNullOrEmpty(Application.productName) ? "App" : Application.productName;
            switch (target)
            {
                case BuildTarget.StandaloneWindows:
                case BuildTarget.StandaloneWindows64:
                    return Path.Combine(defaultDir, $"{productName}.exe");
                case BuildTarget.Android:
                    if (EditorUserBuildSettings.exportAsGoogleAndroidProject)
                        return Path.Combine(defaultDir, productName);
                    return Path.Combine(defaultDir, EditorUserBuildSettings.buildAppBundle ? $"{productName}.aab" : $"{productName}.apk");
                case BuildTarget.StandaloneOSX:
                    return Path.Combine(defaultDir, $"{productName}.app");
                case BuildTarget.StandaloneLinux64:
                    return Path.Combine(defaultDir, productName);
                default:
                    return Path.Combine(defaultDir, productName);
            }
        }
    }
}

