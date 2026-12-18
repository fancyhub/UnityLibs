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
        private static readonly HashSet<BatchLayerManager> s_Managers = new HashSet<BatchLayerManager>();
        internal static int playSession { get; private set; }

        static BatchCanvasEditor()
        {
            AssemblyReloadEvents.beforeAssemblyReload += ReleaseLayers;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void BeginPlaySession() { unchecked { ++playSession; } }

        internal static void Track(BatchLayerManager layers) => s_Managers.Add(layers);
        internal static void Untrack(BatchLayerManager layers) => s_Managers.Remove(layers);

        private static void ReleaseLayers()
        {
            foreach (BatchLayerManager layers in s_Managers) layers.Destroy(true);
            s_Managers.Clear();
        }
    }
}
#endif
