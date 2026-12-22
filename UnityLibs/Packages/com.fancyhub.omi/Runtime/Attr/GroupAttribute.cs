/*************************************************************************************
 * Author  : cunyu.fan
 * Time    : 2024/1/24
 * Title   : 
 * Desc    : 
*************************************************************************************/

using System;
using System.Diagnostics;

namespace FH.Omi
{
    public enum EGroupDir
    {
        Vertical,
        Horizontal,
    }

    public enum EGroupStyle
    {
        None = 0,
        Box,
        Folder,
        Title,
        Toggle,
    }

    [Conditional("UNITY_EDITOR")]
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Method | AttributeTargets.Property, AllowMultiple = true)]
    public class GroupAttribute : LayoutAttribute
    {
#if UNITY_EDITOR
        public readonly string Path;
        public EGroupDir Dir { get; set; } = EGroupDir.Vertical;
        public EGroupStyle Style { get; set; } = EGroupStyle.None;
        public bool TabChild { get; set; }
        public float Order { get; set; } = 0f;
        public bool ShowLabel { get; set; } = true;
        public bool DefaultExpanded { get; set; } = true;
        public string Subtitle { get; set; }
        public string ToggleMemberName { get; set; }
        public float LabelWidth { get; set; } = 0f;
#else
        public EGroupDir Dir { get => default; set { } }
        public EGroupStyle Style { get => default; set { } }
        public bool TabChild { get => false; set { } }
        public float Order { get => 0f; set { } }
        public bool ShowLabel { get => true; set { } }
        public bool DefaultExpanded { get => true; set { } }
        public string Subtitle { get => null; set { } }
        public string ToggleMemberName { get => null; set { } }
        public float LabelWidth { get => 0f; set { } }
#endif

        public GroupAttribute(string path)
        {
#if UNITY_EDITOR
            Path = path;
#endif
        }
    }
}
