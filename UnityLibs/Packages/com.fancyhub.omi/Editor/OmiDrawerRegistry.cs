/*************************************************************************************
 * Author  : cunyu.fan
 * Title   : Omi Custom Drawer Registry
 * Desc    : Lightweight OmiValueDrawer<T> & OmiAttributeDrawer<TAttribute> extension API
*************************************************************************************/

using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace FH.Omi.Editor
{
    public readonly struct OmiDrawerContext
    {
        public readonly UnityEngine.Object RootTarget;
        public readonly object Target;
        public readonly MemberInfo MemberInfo;
        public readonly SerializedProperty SerializedProperty;
        public readonly Type ValueType;

        public OmiDrawerContext(UnityEngine.Object rootTarget, object target, MemberInfo memberInfo, SerializedProperty serializedProperty, Type valueType)
        {
            RootTarget = rootTarget;
            Target = target;
            MemberInfo = memberInfo;
            SerializedProperty = serializedProperty;
            ValueType = valueType;
        }
    }

    public abstract class OmiValueDrawer
    {
        protected OmiDrawerContext Context { get; private set; }

        internal object DrawInternal(GUIContent label, object value, OmiDrawerContext context)
        {
            Context = context;
            return DrawObject(label, value);
        }

        protected abstract object DrawObject(GUIContent label, object value);
    }

    public abstract class OmiValueDrawer<T> : OmiValueDrawer
    {
        protected sealed override object DrawObject(GUIContent label, object value)
        {
            T typed = value is T t ? t : default;
            return DrawValue(label, typed);
        }

        protected abstract T DrawValue(GUIContent label, T value);
    }

    public abstract class OmiAttributeDrawer
    {
        protected OmiDrawerContext Context { get; private set; }

        internal bool DrawInternal(BaseAttribute attribute, GUIContent label, OmiDrawerContext context)
        {
            Context = context;
            return DrawAttributeObject(attribute, label);
        }

        protected abstract bool DrawAttributeObject(BaseAttribute attribute, GUIContent label);
    }

    public abstract class OmiAttributeDrawer<TAttribute> : OmiAttributeDrawer where TAttribute : BaseAttribute
    {
        protected sealed override bool DrawAttributeObject(BaseAttribute attribute, GUIContent label)
        {
            return DrawAttribute((TAttribute)attribute, label);
        }

        /// <summary>
        /// Return true if this drawer completely handled drawing the field; return false to let default drawing continue.
        /// </summary>
        protected abstract bool DrawAttribute(TAttribute attribute, GUIContent label);
    }

    internal static class OmiDrawerRegistry
    {
        private static bool _Initialized;
        private static readonly Dictionary<Type, OmiValueDrawer> _ValueDrawers = new Dictionary<Type, OmiValueDrawer>();
        private static readonly Dictionary<Type, OmiAttributeDrawer> _AttributeDrawers = new Dictionary<Type, OmiAttributeDrawer>();

        private static void _EnsureInitialized()
        {
            if (_Initialized)
                return;
            _Initialized = true;

            foreach (var type in TypeCache.GetTypesDerivedFrom<OmiValueDrawer>())
            {
                if (type.IsAbstract || type.IsGenericType)
                    continue;

                Type targetType = _GetGenericBaseArg(type, typeof(OmiValueDrawer<>));
                if (targetType == null || _ValueDrawers.ContainsKey(targetType))
                    continue;

                try
                {
                    _ValueDrawers[targetType] = (OmiValueDrawer)Activator.CreateInstance(type);
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[Omi] Failed to instantiate OmiValueDrawer '{type.FullName}': {ex.Message}");
                }
            }

            foreach (var type in TypeCache.GetTypesDerivedFrom<OmiAttributeDrawer>())
            {
                if (type.IsAbstract || type.IsGenericType)
                    continue;

                Type attrType = _GetGenericBaseArg(type, typeof(OmiAttributeDrawer<>));
                if (attrType == null || _AttributeDrawers.ContainsKey(attrType))
                    continue;

                try
                {
                    _AttributeDrawers[attrType] = (OmiAttributeDrawer)Activator.CreateInstance(type);
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[Omi] Failed to instantiate OmiAttributeDrawer '{type.FullName}': {ex.Message}");
                }
            }
        }

        public static bool TryDrawValue(Type valueType, GUIContent label, object value, OmiDrawerContext context, out object newValue)
        {
            newValue = value;
            if (valueType == null)
                return false;

            _EnsureInitialized();
            if (_ValueDrawers.Count == 0)
                return false;

            if (_ValueDrawers.TryGetValue(valueType, out var drawer))
            {
                newValue = drawer.DrawInternal(label, value, context);
                return true;
            }

            return false;
        }

        public static bool TryDrawAttributes(MemberInfo member, GUIContent label, OmiDrawerContext context)
        {
            if (member == null)
                return false;

            _EnsureInitialized();
            if (_AttributeDrawers.Count == 0)
                return false;

            bool handled = false;
            foreach (var attr in member.GetCustomAttributes<BaseAttribute>(true))
            {
                if (_AttributeDrawers.TryGetValue(attr.GetType(), out var drawer))
                {
                    if (drawer.DrawInternal(attr, label, context))
                        handled = true;
                }
            }
            return handled;
        }

        private static Type _GetGenericBaseArg(Type type, Type genericBaseDef)
        {
            for (Type cur = type.BaseType; cur != null && cur != typeof(object); cur = cur.BaseType)
            {
                if (cur.IsGenericType && cur.GetGenericTypeDefinition() == genericBaseDef)
                    return cur.GetGenericArguments()[0];
            }
            return null;
        }
    }
}
