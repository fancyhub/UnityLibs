/*************************************************************************************
 * Author  : cunyu.fan
 * Title   : Advanced Field & Class Attributes
 * Desc    : InlineButton, PropertyRange, DisplayAsString, ToggleLeft, EnumPaging,
 *           AssetsOnly, SceneObjectsOnly, ChildGameObjectsOnly, DelayedProperty,
 *           Wrap, InlineProperty, HideMonoScript, TypeInfoBox, Searchable
*************************************************************************************/

using System;
using System.Diagnostics;

namespace FH.Omi
{
    [Conditional("UNITY_EDITOR")]
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property, AllowMultiple = true)]
    public sealed class InlineButtonAttribute : BaseAttribute
    {
#if UNITY_EDITOR
        public readonly string Action;
        public readonly string Label;
#endif

        public InlineButtonAttribute(string action, string label = null)
        {
#if UNITY_EDITOR
            Action = action;
            Label = label;
#endif
        }
    }

    [Conditional("UNITY_EDITOR")]
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property, AllowMultiple = false)]
    public sealed class PropertyRangeAttribute : BaseAttribute
    {
#if UNITY_EDITOR
        public readonly double Min;
        public readonly double Max;
        public readonly string MinGetter;
        public readonly string MaxGetter;
#endif

        public PropertyRangeAttribute(double min, double max)
        {
#if UNITY_EDITOR
            Min = min;
            Max = max;
#endif
        }

        public PropertyRangeAttribute(double min, string maxGetter)
        {
#if UNITY_EDITOR
            Min = min;
            MaxGetter = maxGetter;
#endif
        }

        public PropertyRangeAttribute(string minGetter, double max)
        {
#if UNITY_EDITOR
            MinGetter = minGetter;
            Max = max;
#endif
        }

        public PropertyRangeAttribute(string minGetter, string maxGetter)
        {
#if UNITY_EDITOR
            MinGetter = minGetter;
            MaxGetter = maxGetter;
#endif
        }
    }

    [Conditional("UNITY_EDITOR")]
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property, AllowMultiple = false)]
    public sealed class DisplayAsStringAttribute : BaseAttribute
    {
#if UNITY_EDITOR
        public readonly bool Overflow;
#endif

        public DisplayAsStringAttribute(bool overflow = true)
        {
#if UNITY_EDITOR
            Overflow = overflow;
#endif
        }
    }

    [Conditional("UNITY_EDITOR")]
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property, AllowMultiple = false)]
    public sealed class ToggleLeftAttribute : BaseAttribute
    {
    }

    [Conditional("UNITY_EDITOR")]
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property, AllowMultiple = false)]
    public sealed class EnumPagingAttribute : BaseAttribute
    {
    }

    [Conditional("UNITY_EDITOR")]
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property, AllowMultiple = false)]
    public sealed class AssetsOnlyAttribute : BaseAttribute
    {
    }

    [Conditional("UNITY_EDITOR")]
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property, AllowMultiple = false)]
    public sealed class SceneObjectsOnlyAttribute : BaseAttribute
    {
    }

    [Conditional("UNITY_EDITOR")]
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property, AllowMultiple = false)]
    public sealed class ChildGameObjectsOnlyAttribute : BaseAttribute
    {
#if UNITY_EDITOR
        public readonly bool IncludeSelf;
#endif

        public ChildGameObjectsOnlyAttribute(bool includeSelf = true)
        {
#if UNITY_EDITOR
            IncludeSelf = includeSelf;
#endif
        }
    }

    [Conditional("UNITY_EDITOR")]
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property, AllowMultiple = false)]
    public sealed class DelayedPropertyAttribute : BaseAttribute
    {
    }

    [Conditional("UNITY_EDITOR")]
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property, AllowMultiple = false)]
    public sealed class WrapAttribute : BaseAttribute
    {
#if UNITY_EDITOR
        public readonly double Min;
        public readonly double Max;
#endif

        public WrapAttribute(double min, double max)
        {
#if UNITY_EDITOR
            Min = min;
            Max = max;
#endif
        }
    }

    [Conditional("UNITY_EDITOR")]
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property | AttributeTargets.Class | AttributeTargets.Struct, AllowMultiple = false)]
    public sealed class InlinePropertyAttribute : BaseAttribute
    {
#if UNITY_EDITOR
        public float LabelWidth;
#else
        public float LabelWidth { get => 0f; set { } }
#endif
    }

    [Conditional("UNITY_EDITOR")]
    [AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = true)]
    public sealed class HideMonoScriptAttribute : BaseAttribute
    {
    }

    [Conditional("UNITY_EDITOR")]
    [AttributeUsage(AttributeTargets.Class, AllowMultiple = true, Inherited = true)]
    public sealed class TypeInfoBoxAttribute : BaseAttribute
    {
#if UNITY_EDITOR
        public readonly string Message;
        public readonly InfoMessageType InfoMessageType;
#endif

        public TypeInfoBoxAttribute(string message, InfoMessageType infoMessageType = InfoMessageType.Info)
        {
#if UNITY_EDITOR
            Message = message;
            InfoMessageType = infoMessageType;
#endif
        }
    }

    [Conditional("UNITY_EDITOR")]
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Field | AttributeTargets.Property, AllowMultiple = false)]
    public sealed class SearchableAttribute : BaseAttribute
    {
    }
}
