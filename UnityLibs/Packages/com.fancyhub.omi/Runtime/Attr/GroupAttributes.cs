/*************************************************************************************
 * Author  : cunyu.fan
 * Title   : Group Attributes
 * Desc    : Odin-style layout group attributes built on GroupAttribute
*************************************************************************************/

using System;
using System.Diagnostics;

namespace FH.Omi
{
    [Conditional("UNITY_EDITOR")]
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Method | AttributeTargets.Property, AllowMultiple = true)]
    public sealed class BoxGroupAttribute : GroupAttribute
    {
        public BoxGroupAttribute(string path, bool showLabel = true, float order = 0f) : base(path)
        {
#if UNITY_EDITOR
            Style = EGroupStyle.Box;
            ShowLabel = showLabel;
            Order = order;
#endif
        }
    }

    [Conditional("UNITY_EDITOR")]
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Method | AttributeTargets.Property, AllowMultiple = true)]
    public sealed class FoldoutGroupAttribute : GroupAttribute
    {
        public FoldoutGroupAttribute(string path, bool expanded = true, float order = 0f) : base(path)
        {
#if UNITY_EDITOR
            Style = EGroupStyle.Folder;
            DefaultExpanded = expanded;
            Order = order;
#endif
        }
    }

    [Conditional("UNITY_EDITOR")]
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Method | AttributeTargets.Property, AllowMultiple = true)]
    public sealed class TabGroupAttribute : GroupAttribute
    {
#if UNITY_EDITOR
        public readonly string TabGroupName;
        public readonly string TabName;
#endif

        public TabGroupAttribute(string tabName, float order = 0f)
            : this("_DefaultTabGroup", tabName, order)
        {
        }

        public TabGroupAttribute(string group, string tabName, float order = 0f)
            : base(string.IsNullOrEmpty(group) ? tabName : $"{group}/{tabName}")
        {
#if UNITY_EDITOR
            TabGroupName = string.IsNullOrEmpty(group) ? "_DefaultTabGroup" : group;
            TabName = tabName;
            Order = order;
#endif
        }
    }

    [Conditional("UNITY_EDITOR")]
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Method | AttributeTargets.Property, AllowMultiple = true)]
    public sealed class HorizontalGroupAttribute : GroupAttribute
    {
#if UNITY_EDITOR
        public float Width { get; set; }
        public float MarginLeft { get; set; }
        public float MarginRight { get; set; }
#else
        public float Width { get => 0f; set { } }
        public float MarginLeft { get => 0f; set { } }
        public float MarginRight { get => 0f; set { } }
#endif

        public HorizontalGroupAttribute(string path = "_DefaultHorizontalGroup", float width = 0f, float marginLeft = 0f, float marginRight = 0f, float order = 0f)
            : base(path)
        {
#if UNITY_EDITOR
            Dir = EGroupDir.Horizontal;
            Style = EGroupStyle.None;
            Width = width;
            MarginLeft = marginLeft;
            MarginRight = marginRight;
            Order = order;
#endif
        }
    }

    [Conditional("UNITY_EDITOR")]
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Method | AttributeTargets.Property, AllowMultiple = true)]
    public sealed class VerticalGroupAttribute : GroupAttribute
    {
        public VerticalGroupAttribute(string path = "_DefaultVerticalGroup", float order = 0f) : base(path)
        {
#if UNITY_EDITOR
            Dir = EGroupDir.Vertical;
            Style = EGroupStyle.None;
            Order = order;
#endif
        }
    }

    [Conditional("UNITY_EDITOR")]
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Method | AttributeTargets.Property, AllowMultiple = true)]
    public sealed class TitleGroupAttribute : GroupAttribute
    {
        public TitleGroupAttribute(string title, string subtitle = null, float order = 0f) : base(title)
        {
#if UNITY_EDITOR
            Style = EGroupStyle.Title;
            Subtitle = subtitle;
            Order = order;
#endif
        }
    }

    [Conditional("UNITY_EDITOR")]
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Method | AttributeTargets.Property, AllowMultiple = true)]
    public sealed class ToggleGroupAttribute : GroupAttribute
    {
        public ToggleGroupAttribute(string toggleMemberName, string groupTitle = null, float order = 0f)
            : base(string.IsNullOrEmpty(groupTitle) ? toggleMemberName : groupTitle)
        {
#if UNITY_EDITOR
            Style = EGroupStyle.Toggle;
            ToggleMemberName = toggleMemberName;
            Order = order;
#endif
        }
    }

    [Conditional("UNITY_EDITOR")]
    [AttributeUsage(AttributeTargets.Method, AllowMultiple = true)]
    public sealed class ButtonGroupAttribute : GroupAttribute
    {
        public ButtonGroupAttribute(string group = "_DefaultButtonGroup", float order = 0f) : base(group)
        {
#if UNITY_EDITOR
            Dir = EGroupDir.Horizontal;
            Style = EGroupStyle.None;
            Order = order;
#endif
        }
    }

    [Conditional("UNITY_EDITOR")]
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Method | AttributeTargets.Property, AllowMultiple = true)]
    public sealed class ShowIfGroupAttribute : GroupAttribute
    {
#if UNITY_EDITOR
        public readonly string Condition;
        public readonly object Value;
        public readonly bool HasValue;
#endif

        public ShowIfGroupAttribute(string path, float order = 0f) : base(path)
        {
#if UNITY_EDITOR
            Condition = path;
            HasValue = false;
            Order = order;
#endif
        }

        public ShowIfGroupAttribute(string path, object value, float order = 0f) : base(path)
        {
#if UNITY_EDITOR
            Condition = path;
            Value = value;
            HasValue = true;
            Order = order;
#endif
        }
    }

    [Conditional("UNITY_EDITOR")]
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Method | AttributeTargets.Property, AllowMultiple = true)]
    public sealed class HideIfGroupAttribute : GroupAttribute
    {
#if UNITY_EDITOR
        public readonly string Condition;
        public readonly object Value;
        public readonly bool HasValue;
#endif

        public HideIfGroupAttribute(string path, float order = 0f) : base(path)
        {
#if UNITY_EDITOR
            Condition = path;
            HasValue = false;
            Order = order;
#endif
        }

        public HideIfGroupAttribute(string path, object value, float order = 0f) : base(path)
        {
#if UNITY_EDITOR
            Condition = path;
            Value = value;
            HasValue = true;
            Order = order;
#endif
        }
    }
}
