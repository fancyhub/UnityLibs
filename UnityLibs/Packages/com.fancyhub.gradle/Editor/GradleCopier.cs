/*************************************************************************************
 * Author  : cunyu.fan
 * Time    : 2026/12/1
 * Title   : 
 * Desc    : 
*************************************************************************************/

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.Callbacks;

namespace FH.Gradle
{
    public class GradleCopier : ScriptableObject
    {        
        private static string GetResDir()
        {
            return System.IO.Path.Combine(GetScriptDir(), "Res");
        }

        private static string GetScriptDir([System.Runtime.CompilerServices.CallerFilePath] string path = "")
            => System.IO.Path.GetDirectoryName(path);

        [PostProcessBuild(1001)]
        public static void OnPostProcessBuild(BuildTarget target, string pathToBuiltProject)
        {
            switch (target)
            {
                case BuildTarget.Android:
                    {
                        // 仅导出 Gradle 工程时才拷贝，直接打 APK 不需要
                        if (EditorUserBuildSettings.exportAsGoogleAndroidProject)
                        {
                            CopyDir(GetResDir(), pathToBuiltProject);
                        }
                        break;
                    }
                case BuildTarget.iOS:
                    {
                        //OnPostProcessBuild_iOS(pathToBuiltProject);
                        break;
                    }
            }
        }

        private static void CopyDir(string srcDir, string dstDir)
        {
            var files = System.IO.Directory.GetFiles(srcDir, "*", System.IO.SearchOption.AllDirectories);
            foreach (var p in files)
            {
                if (p.EndsWith(".meta"))
                    continue;
                CopyFile(srcDir, dstDir, p);
            }
        }


        private static void CopyFile(string srcRootDir, string dstRootDir, string srcFile)
        {
            srcRootDir = System.IO.Path.GetFullPath(srcRootDir);
            srcFile = System.IO.Path.GetFullPath(srcFile);

            string relativePath = System.IO.Path.GetRelativePath(srcRootDir, srcFile);
            string dstFile = System.IO.Path.Combine(dstRootDir, relativePath);

            CreateDir(System.IO.Path.GetDirectoryName(dstFile));

            System.IO.File.Copy(srcFile, dstFile, true);
        }

        private static void CreateDir(string dir)
        {
            if (System.IO.Directory.Exists(dir))
                return;
            CreateDir(System.IO.Path.GetDirectoryName(dir));
            System.IO.Directory.CreateDirectory(dir);
        }
    }
}

