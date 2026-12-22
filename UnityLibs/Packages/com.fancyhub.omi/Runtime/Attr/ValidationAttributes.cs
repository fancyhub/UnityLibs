/*************************************************************************************
 * Author  : cunyu.fan
 * Title   : Validation & Callback Attributes
 * Desc    : Odin-style validation, clamping, and value-change callback attributes
*************************************************************************************/

using System;
using System.Diagnostics;

namespace FH.Omi
{
    [Conditional("UNITY_EDITOR")]
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property, AllowMultiple = false)]
    public sealed class RequiredAttribute : BaseAttribute
    {
#if UNITY_EDITOR
        public readonly string ErrorMessage;
        public readonly InfoMessageType MessageType;
#endif

        public RequiredAttribute(string errorMessage = null, InfoMessageType messageType = InfoMessageType.Error)
        {
#if UNITY_EDITOR
            ErrorMessage = errorMessage;
            MessageType = messageType;
#endif
        }
    }

    [Conditional("UNITY_EDITOR")]
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property, AllowMultiple = true)]
    public sealed class ValidateInputAttribute : BaseAttribute
    {
#if UNITY_EDITOR
        public readonly string Condition;
        public readonly string DefaultMessage;
        public readonly InfoMessageType MessageType;
#endif

        public ValidateInputAttribute(string condition, string defaultMessage = null, InfoMessageType messageType = InfoMessageType.Error)
        {
#if UNITY_EDITOR
            Condition = condition;
            DefaultMessage = defaultMessage;
            MessageType = messageType;
#endif
        }
    }

    [Conditional("UNITY_EDITOR")]
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property, AllowMultiple = false)]
    public sealed class MinValueAttribute : BaseAttribute
    {
#if UNITY_EDITOR
        public readonly double MinValue;
#endif

        public MinValueAttribute(double minValue)
        {
#if UNITY_EDITOR
            MinValue = minValue;
#endif
        }
    }

    [Conditional("UNITY_EDITOR")]
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property, AllowMultiple = false)]
    public sealed class MaxValueAttribute : BaseAttribute
    {
#if UNITY_EDITOR
        public readonly double MaxValue;
#endif

        public MaxValueAttribute(double maxValue)
        {
#if UNITY_EDITOR
            MaxValue = maxValue;
#endif
        }
    }

    [Conditional("UNITY_EDITOR")]
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property, AllowMultiple = true)]
    public sealed class OnValueChangedAttribute : BaseAttribute
    {
#if UNITY_EDITOR
        public readonly string Action;
#endif

        public OnValueChangedAttribute(string action)
        {
#if UNITY_EDITOR
            Action = action;
#endif
        }
    }

    [Conditional("UNITY_EDITOR")]
    [AttributeUsage(AttributeTargets.Method, AllowMultiple = false)]
    public sealed class OnInspectorGUIAttribute : BaseAttribute
    {
    }
}
