/*************************************************************************************
 * Author  : cunyu.fan
 * Title   : Display & Styling Attributes
 * Desc    : Odin-style labels, info boxes, colors, bars, sliders, dropdowns, previews
*************************************************************************************/

using System;
using System.Diagnostics;

namespace FH.Omi
{
    public enum InfoMessageType
    {
        None = 0,
        Info = 1,
        Warning = 2,
        Error = 3,
    }

    public enum ObjectFieldAlignment
    {
        Left = 0,
        Center = 1,
        Right = 2,
    }

    [Conditional("UNITY_EDITOR")]
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property | AttributeTargets.Method, AllowMultiple = false)]
    public sealed class PropertyOrderAttribute : BaseAttribute
    {
#if UNITY_EDITOR
        public readonly float Order;
#endif

        public PropertyOrderAttribute(float order = 0f)
        {
#if UNITY_EDITOR
            Order = order;
#endif
        }
    }

    [Conditional("UNITY_EDITOR")]
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property | AttributeTargets.Method, AllowMultiple = false)]
    public sealed class PropertySpaceAttribute : BaseAttribute
    {
#if UNITY_EDITOR
        public readonly float SpaceBefore;
        public readonly float SpaceAfter;
#endif

        public PropertySpaceAttribute(float spaceBefore = 8f, float spaceAfter = 0f)
        {
#if UNITY_EDITOR
            SpaceBefore = spaceBefore;
            SpaceAfter = spaceAfter;
#endif
        }
    }

    [Conditional("UNITY_EDITOR")]
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property | AttributeTargets.Method, AllowMultiple = false)]
    public sealed class IndentAttribute : BaseAttribute
    {
#if UNITY_EDITOR
        public readonly int IndentLevel;
#endif

        public IndentAttribute(int indentLevel = 1)
        {
#if UNITY_EDITOR
            IndentLevel = indentLevel;
#endif
        }
    }

    [Conditional("UNITY_EDITOR")]
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property | AttributeTargets.Method, AllowMultiple = false)]
    public sealed class LabelTextAttribute : BaseAttribute
    {
#if UNITY_EDITOR
        public readonly string Text;
#endif

        public LabelTextAttribute(string text)
        {
#if UNITY_EDITOR
            Text = text;
#endif
        }
    }

    [Conditional("UNITY_EDITOR")]
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property, AllowMultiple = false)]
    public sealed class HideLabelAttribute : BaseAttribute
    {
    }

    [Conditional("UNITY_EDITOR")]
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property, AllowMultiple = false)]
    public sealed class LabelWidthAttribute : BaseAttribute
    {
#if UNITY_EDITOR
        public readonly float Width;
#endif

        public LabelWidthAttribute(float width)
        {
#if UNITY_EDITOR
            Width = width;
#endif
        }
    }

    [Conditional("UNITY_EDITOR")]
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property, AllowMultiple = false)]
    public sealed class SuffixLabelAttribute : BaseAttribute
    {
#if UNITY_EDITOR
        public readonly string Label;
        public readonly bool Overlay;
#endif

        public SuffixLabelAttribute(string label, bool overlay = false)
        {
#if UNITY_EDITOR
            Label = label;
            Overlay = overlay;
#endif
        }
    }

    [Conditional("UNITY_EDITOR")]
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property | AttributeTargets.Method, AllowMultiple = true)]
    public sealed class TitleAttribute : BaseAttribute
    {
#if UNITY_EDITOR
        public readonly string Title;
        public readonly string Subtitle;
        public readonly bool Bold;
        public readonly bool HorizontalLine;
#endif

        public TitleAttribute(string title, string subtitle = null, bool bold = true, bool horizontalLine = true)
        {
#if UNITY_EDITOR
            Title = title;
            Subtitle = subtitle;
            Bold = bold;
            HorizontalLine = horizontalLine;
#endif
        }
    }

    [Conditional("UNITY_EDITOR")]
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property | AttributeTargets.Method, AllowMultiple = true)]
    public sealed class InfoBoxAttribute : BaseAttribute
    {
#if UNITY_EDITOR
        public readonly string Message;
        public readonly InfoMessageType InfoMessageType;
        public readonly string VisibleIf;
#endif

        public InfoBoxAttribute(string message, InfoMessageType infoMessageType = InfoMessageType.Info, string visibleIfMemberName = null)
        {
#if UNITY_EDITOR
            Message = message;
            InfoMessageType = infoMessageType;
            VisibleIf = visibleIfMemberName;
#endif
        }

        public InfoBoxAttribute(string message, string visibleIfMemberName)
            : this(message, InfoMessageType.Info, visibleIfMemberName)
        {
        }
    }

    [Conditional("UNITY_EDITOR")]
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property | AttributeTargets.Method, AllowMultiple = true)]
    public sealed class DetailedInfoBoxAttribute : BaseAttribute
    {
#if UNITY_EDITOR
        public readonly string Message;
        public readonly string Details;
        public readonly InfoMessageType InfoMessageType;
        public readonly string VisibleIf;
#endif

        public DetailedInfoBoxAttribute(string message, string details, InfoMessageType infoMessageType = InfoMessageType.Info, string visibleIfMemberName = null)
        {
#if UNITY_EDITOR
            Message = message;
            Details = details;
            InfoMessageType = infoMessageType;
            VisibleIf = visibleIfMemberName;
#endif
        }
    }

    [Conditional("UNITY_EDITOR")]
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property | AttributeTargets.Method, AllowMultiple = false)]
    public sealed class GUIColorAttribute : BaseAttribute
    {
#if UNITY_EDITOR
        public readonly float R;
        public readonly float G;
        public readonly float B;
        public readonly float A;
        public readonly string GetColor;
#endif

        public GUIColorAttribute(float r, float g, float b, float a = 1f)
        {
#if UNITY_EDITOR
            R = r;
            G = g;
            B = b;
            A = a;
#endif
        }

        /// <summary>
        /// Hex color in 0xRRGGBBAA format, e.g. 0x66E699FF.
        /// </summary>
        public GUIColorAttribute(uint rgba)
        {
#if UNITY_EDITOR
            R = ((rgba >> 24) & 0xFF) / 255f;
            G = ((rgba >> 16) & 0xFF) / 255f;
            B = ((rgba >> 8) & 0xFF) / 255f;
            A = (rgba & 0xFF) / 255f;
#endif
        }

        /// <summary>
        /// Member name returning Color, or hex string starting with '#' (#RRGGBB / #RRGGBBAA).
        /// </summary>
        public GUIColorAttribute(string getColor)
        {
#if UNITY_EDITOR
            GetColor = getColor;
            R = 1f;
            G = 1f;
            B = 1f;
            A = 1f;
#endif
        }
    }

    [Conditional("UNITY_EDITOR")]
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property, AllowMultiple = false)]
    public sealed class ProgressBarAttribute : BaseAttribute
    {
#if UNITY_EDITOR
        public readonly double Min;
        public readonly double Max;
        public readonly string MinGetter;
        public readonly string MaxGetter;
        public float R = 0.15f;
        public float G = 0.47f;
        public float B = 0.74f;
        public int Height = 16;
        public bool Segmented = false;
        public bool DrawValueLabel = true;
#else
        public float R { get => 0f; set { } }
        public float G { get => 0f; set { } }
        public float B { get => 0f; set { } }
        public int Height { get => 16; set { } }
        public bool Segmented { get => false; set { } }
        public bool DrawValueLabel { get => true; set { } }
#endif

        public ProgressBarAttribute(double min, double max, float r = 0.15f, float g = 0.47f, float b = 0.74f)
        {
#if UNITY_EDITOR
            Min = min;
            Max = max;
            R = r;
            G = g;
            B = b;
#endif
        }

        public ProgressBarAttribute(double min, string maxGetter, float r = 0.15f, float g = 0.47f, float b = 0.74f)
        {
#if UNITY_EDITOR
            Min = min;
            MaxGetter = maxGetter;
            R = r;
            G = g;
            B = b;
#endif
        }

        public ProgressBarAttribute(string minGetter, string maxGetter, float r = 0.15f, float g = 0.47f, float b = 0.74f)
        {
#if UNITY_EDITOR
            MinGetter = minGetter;
            MaxGetter = maxGetter;
            R = r;
            G = g;
            B = b;
#endif
        }
    }

    [Conditional("UNITY_EDITOR")]
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property, AllowMultiple = false)]
    public sealed class PreviewFieldAttribute : BaseAttribute
    {
#if UNITY_EDITOR
        public readonly float Height;
        public readonly ObjectFieldAlignment Alignment;
#endif

        public PreviewFieldAttribute(float height = 64f, ObjectFieldAlignment alignment = ObjectFieldAlignment.Left)
        {
#if UNITY_EDITOR
            Height = height;
            Alignment = alignment;
#endif
        }
    }

    [Conditional("UNITY_EDITOR")]
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property, AllowMultiple = false)]
    public sealed class EnumToggleButtonsAttribute : BaseAttribute
    {
    }

    [Conditional("UNITY_EDITOR")]
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property, AllowMultiple = false)]
    public sealed class MinMaxSliderAttribute : BaseAttribute
    {
#if UNITY_EDITOR
        public readonly float MinValue;
        public readonly float MaxValue;
        public readonly bool ShowFields;
#endif

        public MinMaxSliderAttribute(float minValue, float maxValue, bool showFields = true)
        {
#if UNITY_EDITOR
            MinValue = minValue;
            MaxValue = maxValue;
            ShowFields = showFields;
#endif
        }
    }

    [Conditional("UNITY_EDITOR")]
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property, AllowMultiple = false)]
    public sealed class ValueDropdownAttribute : BaseAttribute
    {
#if UNITY_EDITOR
        public readonly string ValuesGetter;
#endif

        public ValueDropdownAttribute(string valuesGetter)
        {
#if UNITY_EDITOR
            ValuesGetter = valuesGetter;
#endif
        }
    }

    [Conditional("UNITY_EDITOR")]
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property, AllowMultiple = false)]
    public sealed class InlineEditorAttribute : BaseAttribute
    {
#if UNITY_EDITOR
        public readonly bool Expanded;
#endif

        public InlineEditorAttribute(bool expanded = false)
        {
#if UNITY_EDITOR
            Expanded = expanded;
#endif
        }
    }

    [Conditional("UNITY_EDITOR")]
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property, AllowMultiple = false)]
    public sealed class FolderPathAttribute : BaseAttribute
    {
#if UNITY_EDITOR
        public bool AbsolutePath;
        public string ParentFolder;
#else
        public bool AbsolutePath { get => false; set { } }
        public string ParentFolder { get => null; set { } }
#endif
    }

    [Conditional("UNITY_EDITOR")]
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property, AllowMultiple = false)]
    public sealed class FilePathAttribute : BaseAttribute
    {
#if UNITY_EDITOR
        public bool AbsolutePath;
        public string Extensions;
        public string ParentFolder;
#else
        public bool AbsolutePath { get => false; set { } }
        public string Extensions { get => null; set { } }
        public string ParentFolder { get => null; set { } }
#endif
    }

    [Conditional("UNITY_EDITOR")]
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property, AllowMultiple = false)]
    public sealed class MultiLinePropertyAttribute : BaseAttribute
    {
#if UNITY_EDITOR
        public readonly int Lines;
#endif

        public MultiLinePropertyAttribute(int lines = 3)
        {
#if UNITY_EDITOR
            Lines = lines < 1 ? 1 : lines;
#endif
        }
    }
}
