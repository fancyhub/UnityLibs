/*************************************************************************************
 * Author  : cunyu.fan
 * Title   : Omi DLL Builder
 * Desc    : Builds fancyhub.omi.dll and fancyhub.omi.editor.dll using AssemblyBuilder
*************************************************************************************/

using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.Compilation;
using UnityEngine;

namespace FH.Omi.BuildTools
{
    public sealed class DllBuildOptions
    {
        public string OutputDllPath;
        public string SourceDirectory;
        public string[] ScriptPaths;
        public bool IsEditorAssembly;
        public string AssemblyTitle;
        public string AssemblyDescription;
        public string AssemblyCompany = "fancyhub";
        public string AssemblyVersion = "1.0.0.0";
        public string[] AdditionalDefines;
        public string[] AdditionalReferences;
        public string[] ExcludeAssemblyNames;
        public string[] AdditionalCompilerArguments = new[] { "-nowarn:0649" };
    }

    public static class OmiDllBuilder
    {
        private const string PackageRoot = "Packages/com.fancyhub.omi";
        private const string DefaultOutputRoot = "ProjTemp/OmiDlls";
        private const string LastOutputDirPrefKey = "FH.Omi.BuildTools.LastOutputDir";

        [MenuItem("Tools/FancyHub/Omi/Build DLLs")]
        public static void BuildDlls()
        {
            string packageFullPath = Path.GetFullPath(PackageRoot);
            string runtimeDir = Path.Combine(packageFullPath, "Runtime");
            string editorDir = Path.Combine(packageFullPath, "Editor");

            if (!Directory.Exists(runtimeDir) || !Directory.Exists(editorDir))
            {
                Debug.LogError($"[Omi] Cannot locate Runtime/Editor folders under: {packageFullPath}");
                return;
            }

            string defaultDir = EditorPrefs.GetString(LastOutputDirPrefKey, Path.GetFullPath(DefaultOutputRoot));
            if (!Directory.Exists(defaultDir))
                defaultDir = Path.GetFullPath(DefaultOutputRoot);

            string selectedDir = EditorUtility.OpenFolderPanel("Select Omi DLL Output Directory", defaultDir, string.Empty);
            if (string.IsNullOrEmpty(selectedDir))
                return;

            EditorPrefs.SetString(LastOutputDirPrefKey, selectedDir);

            string outputFullPath = Path.GetFullPath(selectedDir);
            string runtimeDllPath = Path.Combine(outputFullPath, "fancyhub.omi.dll");
            string editorDllPath = Path.Combine(outputFullPath, "fancyhub.omi.editor.dll");
            string[] excludeNames = new[] { "fancyhub.omi", "fancyhub.omi.editor" };

            var runtimeOptions = new DllBuildOptions
            {
                OutputDllPath = runtimeDllPath,
                SourceDirectory = runtimeDir,
                IsEditorAssembly = false,
                AssemblyTitle = "fancyhub.omi",
                AssemblyDescription = "Oh My Inspector of Unity (Runtime, Pure C#)",
                AdditionalDefines = new[] { "UNITY_EDITOR" },
                ExcludeAssemblyNames = excludeNames,
            };

            var editorOptions = new DllBuildOptions
            {
                OutputDllPath = editorDllPath,
                SourceDirectory = editorDir,
                IsEditorAssembly = true,
                AssemblyTitle = "fancyhub.omi.editor",
                AssemblyDescription = "Oh My Inspector of Unity (Editor, Min Unity 2020.2)",
                AdditionalReferences = new[] { runtimeDllPath },
                ExcludeAssemblyNames = excludeNames,
            };

            BuildDll(runtimeOptions, runtimeOk =>
            {
                if (!runtimeOk)
                    return;

                EditorApplication.delayCall += () =>
                {
                    BuildDll(editorOptions, editorOk =>
                    {
                        if (!editorOk)
                            return;

                        Debug.Log($"[Omi] DLLs built successfully:\n  Runtime: {runtimeDllPath}\n  Editor : {editorDllPath}");
                        EditorUtility.RevealInFinder(runtimeDllPath);
                    });
                };
            });
        }

        public static void BuildDll(DllBuildOptions options, Action<bool> onComplete = null)
        {
            if (options == null || string.IsNullOrEmpty(options.OutputDllPath))
            {
                Debug.LogError("[Omi] DllBuildOptions or OutputDllPath is empty.");
                onComplete?.Invoke(false);
                return;
            }

            string[] scripts = options.ScriptPaths;
            if ((scripts == null || scripts.Length == 0) && !string.IsNullOrEmpty(options.SourceDirectory))
            {
                if (!Directory.Exists(options.SourceDirectory))
                {
                    Debug.LogError($"[Omi] SourceDirectory does not exist: {options.SourceDirectory}");
                    onComplete?.Invoke(false);
                    return;
                }
                scripts = Directory.GetFiles(options.SourceDirectory, "*.cs", SearchOption.AllDirectories);
            }

            if (scripts == null || scripts.Length == 0)
            {
                Debug.LogError($"[Omi] No scripts found to compile for: {options.OutputDllPath}");
                onComplete?.Invoke(false);
                return;
            }

            string outputDllPath = Path.GetFullPath(options.OutputDllPath);
            string outputDir = Path.GetDirectoryName(outputDllPath);
            if (!string.IsNullOrEmpty(outputDir))
                Directory.CreateDirectory(outputDir);

            string asmInfoPath = _CreateTempAssemblyInfo(options, Path.GetFileNameWithoutExtension(outputDllPath));
            string[] finalScripts = _AppendScript(scripts, asmInfoPath);

            var compilerOptions = new ScriptCompilerOptions();
            if (options.AdditionalCompilerArguments != null && options.AdditionalCompilerArguments.Length > 0)
                compilerOptions.AdditionalCompilerArguments = options.AdditionalCompilerArguments;

            var builder = new AssemblyBuilder(outputDllPath, finalScripts)
            {
                flags = options.IsEditorAssembly ? AssemblyBuilderFlags.EditorAssembly : AssemblyBuilderFlags.None,
                referencesOptions = ReferencesOptions.UseEngineModules,
                compilerOptions = compilerOptions,
            };

            if (options.AdditionalDefines != null && options.AdditionalDefines.Length > 0)
                builder.additionalDefines = options.AdditionalDefines;

            if (options.AdditionalReferences != null && options.AdditionalReferences.Length > 0)
                builder.additionalReferences = options.AdditionalReferences;

            string[] excludeRefs = _GetExistingAssemblyPaths(options.ExcludeAssemblyNames);
            if (excludeRefs.Length > 0)
                builder.excludeReferences = excludeRefs;

            builder.buildFinished += (assemblyPath, messages) =>
            {
                _TryDeleteFile(asmInfoPath);
                bool hasError = false;
                if (messages != null)
                {
                    foreach (var msg in messages)
                    {
                        if (msg.type == CompilerMessageType.Error)
                        {
                            hasError = true;
                            Debug.LogError($"[Omi Build] {msg.message}");
                        }
                        else if (msg.type == CompilerMessageType.Warning)
                        {
                            Debug.LogWarning($"[Omi Build] {msg.message}");
                        }
                    }
                }

                if (hasError)
                    Debug.LogError($"[Omi] Failed to build: {assemblyPath}");

                onComplete?.Invoke(!hasError);
            };

            if (!builder.Build())
            {
                _TryDeleteFile(asmInfoPath);
                Debug.LogError($"[Omi] Failed to start AssemblyBuilder for: {outputDllPath}");
                onComplete?.Invoke(false);
            }
        }

        private static string[] _GetExistingAssemblyPaths(string[] assemblyNames)
        {
            var list = new List<string>();
            if (assemblyNames == null || assemblyNames.Length == 0)
                return list.ToArray();

            foreach (var asm in CompilationPipeline.GetAssemblies())
            {
                foreach (var name in assemblyNames)
                {
                    if (string.Equals(asm.name, name, StringComparison.OrdinalIgnoreCase))
                    {
                        if (!string.IsNullOrEmpty(asm.outputPath))
                            list.Add(asm.outputPath);
                        break;
                    }
                }
            }
            return list.ToArray();
        }

        private static string _CreateTempAssemblyInfo(DllBuildOptions options, string fallbackTitle)
        {
            string title = string.IsNullOrEmpty(options.AssemblyTitle) ? fallbackTitle : options.AssemblyTitle;
            string description = options.AssemblyDescription ?? string.Empty;
            string company = options.AssemblyCompany ?? string.Empty;
            string version = string.IsNullOrEmpty(options.AssemblyVersion) ? "1.0.0.0" : options.AssemblyVersion;

            string path = Path.Combine(Path.GetTempPath(), $"{title}.AssemblyInfo.{Guid.NewGuid():N}.cs");
            var sb = new StringBuilder();
            sb.AppendLine("using System.Reflection;");
            sb.AppendLine();
            sb.AppendLine($"[assembly: AssemblyTitle(\"{title}\")]");
            sb.AppendLine($"[assembly: AssemblyDescription(\"{description}\")]");
            sb.AppendLine($"[assembly: AssemblyCompany(\"{company}\")]");
            sb.AppendLine($"[assembly: AssemblyVersion(\"{version}\")]");
            File.WriteAllText(path, sb.ToString(), Encoding.UTF8);
            return path;
        }

        private static string[] _AppendScript(string[] scripts, string extraScript)
        {
            var result = new string[scripts.Length + 1];
            Array.Copy(scripts, result, scripts.Length);
            result[scripts.Length] = extraScript;
            return result;
        }

        private static void _TryDeleteFile(string path)
        {
            try
            {
                if (!string.IsNullOrEmpty(path) && File.Exists(path))
                    File.Delete(path);
            }
            catch
            {
            }
        }
    }
}
