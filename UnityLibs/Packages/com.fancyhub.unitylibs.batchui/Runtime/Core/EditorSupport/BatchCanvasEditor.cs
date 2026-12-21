/*************************************************************************************
 * Author  : cunyu.fan
 * Time    : 2026/12/17
 * Title   : 
 * Desc    : 
*************************************************************************************/

#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace FH.BatchUI
{
    /// <summary>Tracks editor play sessions and cleans up hidden renderers on domain reload.</summary>
    [InitializeOnLoad]
    internal static class BatchCanvasEditor
    {
        // A disabled canvas still owns its renderers until it is destroyed.
        private static readonly HashSet<BatchCanvasDataMgr> s_Managers = new HashSet<BatchCanvasDataMgr>();

        static BatchCanvasEditor()
        {
            AssemblyReloadEvents.beforeAssemblyReload += ReleaseLayers;
        }

        internal static void Track(BatchCanvasDataMgr layers) => s_Managers.Add(layers);
        internal static void Untrack(BatchCanvasDataMgr layers) => s_Managers.Remove(layers);

        private static void ReleaseLayers()
        {
            foreach (BatchCanvasDataMgr layers in s_Managers) layers.Destroy(true);
            s_Managers.Clear();
        }
    }
}
#endif
