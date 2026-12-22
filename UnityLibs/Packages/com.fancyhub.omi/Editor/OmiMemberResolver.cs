/*************************************************************************************
 * Author  : cunyu.fan
 * Title   : Omi Member Resolver
 * Desc    : Reflection helper for conditions, getters, validators, and callbacks
*************************************************************************************/

using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace FH.Omi.Editor
{
    internal static class OmiMemberResolver
    {
        private const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.FlattenHierarchy;

        public static bool EvaluateCondition(object target, string condition, bool hasExpectedValue = false, object expectedValue = null)
        {
            if (target == null || string.IsNullOrEmpty(condition))
                return true;

            bool negate = false;
            string memberName = condition.Trim();
            if (memberName.StartsWith("!"))
            {
                negate = true;
                memberName = memberName.Substring(1).Trim();
            }

            if (!TryGetMemberValue(target, memberName, out object value))
                return true;

            bool result;
            if (hasExpectedValue)
            {
                result = Equals(value, expectedValue);
            }
            else if (value is bool b)
            {
                result = b;
            }
            else if (value is UnityEngine.Object uo)
            {
                result = uo != null;
            }
            else
            {
                result = value != null;
            }

            return negate ? !result : result;
        }

        public static bool TryGetMemberValue(object target, string memberName, out object value)
        {
            value = null;
            if (target == null || string.IsNullOrEmpty(memberName))
                return false;

            Type type = target.GetType();
            while (type != null && type != typeof(object))
            {
                var field = type.GetField(memberName, Flags | BindingFlags.DeclaredOnly);
                if (field != null)
                {
                    value = field.GetValue(field.IsStatic ? null : target);
                    return true;
                }

                var prop = type.GetProperty(memberName, Flags | BindingFlags.DeclaredOnly);
                if (prop != null && prop.CanRead && prop.GetIndexParameters().Length == 0)
                {
                    value = prop.GetValue(prop.GetGetMethod(true).IsStatic ? null : target, null);
                    return true;
                }

                var method = type.GetMethod(memberName, Flags | BindingFlags.DeclaredOnly, null, Type.EmptyTypes, null);
                if (method != null && method.ReturnType != typeof(void))
                {
                    value = method.Invoke(method.IsStatic ? null : target, null);
                    return true;
                }

                type = type.BaseType;
            }

            return false;
        }

        public static bool TrySetMemberValue(object target, string memberName, object value)
        {
            if (target == null || string.IsNullOrEmpty(memberName))
                return false;

            Type type = target.GetType();
            while (type != null && type != typeof(object))
            {
                var field = type.GetField(memberName, Flags | BindingFlags.DeclaredOnly);
                if (field != null)
                {
                    field.SetValue(field.IsStatic ? null : target, value);
                    return true;
                }

                var prop = type.GetProperty(memberName, Flags | BindingFlags.DeclaredOnly);
                if (prop != null && prop.CanWrite && prop.GetIndexParameters().Length == 0)
                {
                    prop.SetValue(prop.GetSetMethod(true).IsStatic ? null : target, value, null);
                    return true;
                }

                type = type.BaseType;
            }

            return false;
        }

        public static bool TryGetDouble(object target, string memberName, double fallback, out double result)
        {
            result = fallback;
            if (string.IsNullOrEmpty(memberName))
                return false;

            if (!TryGetMemberValue(target, memberName, out object val) || val == null)
                return false;

            try
            {
                result = Convert.ToDouble(val);
                return true;
            }
            catch
            {
                return false;
            }
        }

        public static void InvokeAction(object target, string methodName, object arg = null)
        {
            if (target == null || string.IsNullOrEmpty(methodName))
                return;

            Type type = target.GetType();
            while (type != null && type != typeof(object))
            {
                var methods = type.GetMethods(Flags | BindingFlags.DeclaredOnly);
                foreach (var m in methods)
                {
                    if (m.Name != methodName)
                        continue;

                    var ps = m.GetParameters();
                    if (ps.Length == 0)
                    {
                        m.Invoke(m.IsStatic ? null : target, null);
                        return;
                    }
                    if (ps.Length == 1 && (arg == null || ps[0].ParameterType.IsInstanceOfType(arg)))
                    {
                        m.Invoke(m.IsStatic ? null : target, new[] { arg });
                        return;
                    }
                }
                type = type.BaseType;
            }
        }

        public static bool Validate(object target, string condition, object memberValue, ref string message)
        {
            if (target == null || string.IsNullOrEmpty(condition))
                return true;

            Type type = target.GetType();
            while (type != null && type != typeof(object))
            {
                var methods = type.GetMethods(Flags | BindingFlags.DeclaredOnly);
                foreach (var m in methods)
                {
                    if (m.Name != condition || m.ReturnType != typeof(bool))
                        continue;

                    var ps = m.GetParameters();
                    if (ps.Length == 0)
                    {
                        return (bool)m.Invoke(m.IsStatic ? null : target, null);
                    }
                    if (ps.Length == 1)
                    {
                        return (bool)m.Invoke(m.IsStatic ? null : target, new[] { memberValue });
                    }
                    if (ps.Length == 2 && (ps[1].IsOut || ps[1].ParameterType == typeof(string).MakeByRefType()))
                    {
                        var args = new object[] { memberValue, message };
                        bool ok = (bool)m.Invoke(m.IsStatic ? null : target, args);
                        if (args[1] is string customMsg && !string.IsNullOrEmpty(customMsg))
                            message = customMsg;
                        return ok;
                    }
                }
                type = type.BaseType;
            }

            return EvaluateCondition(target, condition);
        }

        public static List<(string Label, object Value)> ResolveDropdownItems(object target, string getterName)
        {
            var items = new List<(string, object)>();
            if (!TryGetMemberValue(target, getterName, out object raw) || raw == null)
                return items;

            if (raw is IDictionary dict)
            {
                foreach (DictionaryEntry entry in dict)
                {
                    items.Add((entry.Key?.ToString() ?? "Null", entry.Value));
                }
                return items;
            }

            if (raw is IEnumerable enumerable)
            {
                foreach (var item in enumerable)
                {
                    items.Add((item?.ToString() ?? "Null", item));
                }
            }

            return items;
        }

        public static MessageType ToUnityMessageType(InfoMessageType type)
        {
            switch (type)
            {
                case InfoMessageType.Info: return MessageType.Info;
                case InfoMessageType.Warning: return MessageType.Warning;
                case InfoMessageType.Error: return MessageType.Error;
                default: return MessageType.None;
            }
        }
    }
}
