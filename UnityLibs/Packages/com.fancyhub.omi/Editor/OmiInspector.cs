/*************************************************************************************
 * Author  : cunyu.fan
 * Title   : Omi Inspector
 * Desc    : Custom Unity Inspector and target/member metadata model
*************************************************************************************/

using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.Serialization;

namespace FH.Omi.Editor
{
    [CanEditMultipleObjects]
    [CustomEditor(typeof(MonoBehaviour), true)]
    public class OmiInspector : UnityEditor.Editor
    {
        protected OmiTargetInfo _TargetInfo;
        private string _SearchFilter = string.Empty;

        protected virtual void OnEnable()
        {
            if (target != null)
                _TargetInfo = new OmiTargetInfo(target, serializedObject);
        }

        public override void OnInspectorGUI()
        {
            if (_TargetInfo == null || target == null)
            {
                base.OnInspectorGUI();
                return;
            }

            serializedObject.Update();
            Type targetType = target.GetType();

            if (!targetType.IsDefined(typeof(HideMonoScriptAttribute), true))
            {
                var scriptProp = serializedObject.FindProperty("m_Script");
                if (scriptProp != null)
                {
                    using (new EditorGUI.DisabledScope(true))
                        EditorGUILayout.PropertyField(scriptProp);
                }
            }

            foreach (var typeBox in targetType.GetCustomAttributes<TypeInfoBoxAttribute>(true))
                EditorGUILayout.HelpBox(typeBox.Message, OmiMemberResolver.ToUnityMessageType(typeBox.InfoMessageType));

            bool isSearchable = targetType.IsDefined(typeof(SearchableAttribute), true);
            if (isSearchable)
            {
                _SearchFilter = EditorGUILayout.TextField(_SearchFilter, EditorStyles.toolbarSearchField);
                EditorGUILayout.Space(2f);
            }

            OmiEditorGUI.SetActiveSearchFilter(isSearchable ? _SearchFilter : null);
            try
            {
                OmiEditorGUI.DrawGroup(_TargetInfo.RootGroup, _TargetInfo);
            }
            finally
            {
                OmiEditorGUI.SetActiveSearchFilter(null);
            }

            serializedObject.ApplyModifiedProperties();
        }
    }

    [CanEditMultipleObjects]
    [CustomEditor(typeof(ScriptableObject), true)]
    public class OmiScriptableObjectInspector : OmiInspector
    {
    }

    public sealed class OmiTargetInfo
    {
        private static readonly HashSet<Type> _StopBaseTypes = new HashSet<Type>
        {
            typeof(object),
            typeof(UnityEngine.Object),
            typeof(Component),
            typeof(Behaviour),
            typeof(MonoBehaviour),
            typeof(ScriptableObject),
            typeof(EditorWindow),
            typeof(OmiEditorWindow),
            typeof(OmiMenuEditorWindow),
        };

        public readonly UnityEngine.Object Target;
        public readonly SerializedObject SerializedObject;

        private List<OmiMemberInfo> _Members;
        private OmiGroupNode _RootGroup;

        public OmiTargetInfo(UnityEngine.Object target, SerializedObject serializedObject)
        {
            Target = target;
            SerializedObject = serializedObject;
        }

        public List<OmiMemberInfo> Members => _Members ?? (_Members = _CollectMembers());

        public OmiGroupNode RootGroup => _RootGroup ?? (_RootGroup = _BuildGroupTree());

        private OmiGroupNode _BuildGroupTree()
        {
            var root = new OmiGroupNode(null);
            foreach (var member in Members)
            {
                string targetPath = null;
                int maxDepth = -1;

                foreach (var attr in member.MemberInfo.GetCustomAttributes<GroupAttribute>(true))
                {
                    root.RegisterGroup(attr, member.DeclarationIndex);
                    int depth = string.IsNullOrEmpty(attr.Path) ? 0 : attr.Path.Split('/').Length;
                    if (depth >= maxDepth)
                    {
                        maxDepth = depth;
                        targetPath = attr.Path;
                    }
                }

                root.AddMember(targetPath, member);
            }

            root.SortRecursive();
            return root;
        }

        private List<OmiMemberInfo> _CollectMembers()
        {
            var result = new List<OmiMemberInfo>();
            var hierarchy = new List<Type>();

            for (Type current = Target.GetType(); current != null && !_StopBaseTypes.Contains(current); current = current.BaseType)
                hierarchy.Add(current);

            hierarchy.Reverse();

            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
            int declIndex = 0;

            foreach (var type in hierarchy)
            {
                foreach (var field in type.GetFields(flags))
                {
                    var info = OmiMemberInfo.TryCreate(this, field, declIndex++);
                    if (info != null)
                        result.Add(info);
                }

                foreach (var prop in type.GetProperties(flags))
                {
                    var info = OmiMemberInfo.TryCreate(this, prop, declIndex++);
                    if (info != null)
                        result.Add(info);
                }

                foreach (var method in type.GetMethods(flags))
                {
                    var info = OmiMemberInfo.TryCreate(this, method, declIndex++);
                    if (info != null)
                        result.Add(info);
                }
            }

            return result;
        }
    }

    public abstract class OmiMemberInfo
    {
        public readonly OmiTargetInfo Target;
        public readonly MemberInfo MemberInfo;
        public readonly float Order;
        public readonly int DeclarationIndex;

        internal OmiMemberInfo(OmiTargetInfo target, MemberInfo memberInfo, int declarationIndex)
        {
            Target = target;
            MemberInfo = memberInfo;
            DeclarationIndex = declarationIndex;
            var orderAttr = memberInfo.GetCustomAttribute<PropertyOrderAttribute>();
            Order = orderAttr != null ? orderAttr.Order : 0f;
        }

        public string Name => MemberInfo.Name;

        public static OmiMemberInfo TryCreate(OmiTargetInfo targetInfo, MemberInfo member, int declarationIndex = 0)
        {
            if (member is FieldInfo fieldInfo)
            {
                if (fieldInfo.IsDefined(typeof(HideInInspector), true) && !fieldInfo.IsDefined(typeof(ShowInInspectorAttribute), true))
                    return null;

                var serializedProp = targetInfo.SerializedObject.FindProperty(fieldInfo.Name);
                if (serializedProp == null)
                {
                    var former = fieldInfo.GetCustomAttribute<FormerlySerializedAsAttribute>();
                    if (former != null)
                        serializedProp = targetInfo.SerializedObject.FindProperty(former.oldName);
                }

                if (serializedProp != null)
                    return new OmiFieldInfo(targetInfo, fieldInfo, serializedProp, declarationIndex);

                if (fieldInfo.IsDefined(typeof(ShowInInspectorAttribute), true))
                    return new OmiFieldInfo(targetInfo, fieldInfo, null, declarationIndex);

                return null;
            }

            if (member is PropertyInfo propInfo)
            {
                if (propInfo.GetIndexParameters().Length == 0 && propInfo.IsDefined(typeof(ShowInInspectorAttribute), true))
                    return new OmiPropertyInfo(targetInfo, propInfo, declarationIndex);
                return null;
            }

            if (member is MethodInfo methodInfo)
            {
                if (methodInfo.IsDefined(typeof(ButtonAttribute), true)
                    || methodInfo.IsDefined(typeof(ButtonGroupAttribute), true)
                    || methodInfo.IsDefined(typeof(OnInspectorGUIAttribute), true))
                {
                    return new OmiMethodInfo(targetInfo, methodInfo, declarationIndex);
                }
                return null;
            }

            return null;
        }
    }

    public sealed class OmiFieldInfo : OmiMemberInfo
    {
        public readonly FieldInfo FieldInfo;
        public readonly SerializedProperty SerializedProperty;

        internal OmiFieldInfo(OmiTargetInfo target, FieldInfo fieldInfo, SerializedProperty prop, int declarationIndex)
            : base(target, fieldInfo, declarationIndex)
        {
            FieldInfo = fieldInfo;
            SerializedProperty = prop;
        }
    }

    public sealed class OmiPropertyInfo : OmiMemberInfo
    {
        public readonly PropertyInfo PropertyInfo;

        internal OmiPropertyInfo(OmiTargetInfo target, PropertyInfo propInfo, int declarationIndex)
            : base(target, propInfo, declarationIndex)
        {
            PropertyInfo = propInfo;
        }
    }

    public sealed class OmiMethodInfo : OmiMemberInfo
    {
        public readonly MethodInfo MethodInfo;

        internal OmiMethodInfo(OmiTargetInfo target, MethodInfo methodInfo, int declarationIndex)
            : base(target, methodInfo, declarationIndex)
        {
            MethodInfo = methodInfo;
        }
    }
}
