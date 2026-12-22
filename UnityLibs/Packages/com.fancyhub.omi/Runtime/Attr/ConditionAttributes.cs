/*************************************************************************************
 * Author  : cunyu.fan
 * Title   : Condition & State Attributes
 * Desc    : Odin-style visibility, enabled state, and inspector exposure attributes
*************************************************************************************/

using System;
using System.Diagnostics;

namespace FH.Omi
{
    [Conditional("UNITY_EDITOR")]
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property | AttributeTargets.Method, AllowMultiple = true)]
    public sealed class ShowIfAttribute : BaseAttribute
    {
#if UNITY_EDITOR
        public readonly string Condition;
        public readonly object Value;
        public readonly bool HasValue;
#endif

        public ShowIfAttribute(string condition)
        {
#if UNITY_EDITOR
            Condition = condition;
            HasValue = false;
#endif
        }

        public ShowIfAttribute(string condition, object optionalValue)
        {
#if UNITY_EDITOR
            Condition = condition;
            Value = optionalValue;
            HasValue = true;
#endif
        }
    }

    [Conditional("UNITY_EDITOR")]
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property | AttributeTargets.Method, AllowMultiple = true)]
    public sealed class HideIfAttribute : BaseAttribute
    {
#if UNITY_EDITOR
        public readonly string Condition;
        public readonly object Value;
        public readonly bool HasValue;
#endif

        public HideIfAttribute(string condition)
        {
#if UNITY_EDITOR
            Condition = condition;
            HasValue = false;
#endif
        }

        public HideIfAttribute(string condition, object optionalValue)
        {
#if UNITY_EDITOR
            Condition = condition;
            Value = optionalValue;
            HasValue = true;
#endif
        }
    }

    [Conditional("UNITY_EDITOR")]
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property | AttributeTargets.Method, AllowMultiple = true)]
    public sealed class EnableIfAttribute : BaseAttribute
    {
#if UNITY_EDITOR
        public readonly string Condition;
        public readonly object Value;
        public readonly bool HasValue;
#endif

        public EnableIfAttribute(string condition)
        {
#if UNITY_EDITOR
            Condition = condition;
            HasValue = false;
#endif
        }

        public EnableIfAttribute(string condition, object optionalValue)
        {
#if UNITY_EDITOR
            Condition = condition;
            Value = optionalValue;
            HasValue = true;
#endif
        }
    }

    [Conditional("UNITY_EDITOR")]
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property | AttributeTargets.Method, AllowMultiple = true)]
    public sealed class DisableIfAttribute : BaseAttribute
    {
#if UNITY_EDITOR
        public readonly string Condition;
        public readonly object Value;
        public readonly bool HasValue;
#endif

        public DisableIfAttribute(string condition)
        {
#if UNITY_EDITOR
            Condition = condition;
            HasValue = false;
#endif
        }

        public DisableIfAttribute(string condition, object optionalValue)
        {
#if UNITY_EDITOR
            Condition = condition;
            Value = optionalValue;
            HasValue = true;
#endif
        }
    }

    [Conditional("UNITY_EDITOR")]
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property, AllowMultiple = false)]
    public sealed class ReadOnlyAttribute : BaseAttribute
    {
    }

    [Conditional("UNITY_EDITOR")]
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property, AllowMultiple = false)]
    public sealed class ShowInInspectorAttribute : BaseAttribute
    {
    }

    [Conditional("UNITY_EDITOR")]
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property | AttributeTargets.Method, AllowMultiple = false)]
    public sealed class DisableInPlayModeAttribute : BaseAttribute
    {
    }

    [Conditional("UNITY_EDITOR")]
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property | AttributeTargets.Method, AllowMultiple = false)]
    public sealed class DisableInEditorModeAttribute : BaseAttribute
    {
    }

    [Conditional("UNITY_EDITOR")]
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property | AttributeTargets.Method, AllowMultiple = false)]
    public sealed class HideInPlayModeAttribute : BaseAttribute
    {
    }

    [Conditional("UNITY_EDITOR")]
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property | AttributeTargets.Method, AllowMultiple = false)]
    public sealed class HideInEditorModeAttribute : BaseAttribute
    {
    }
}
