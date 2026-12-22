/*************************************************************************************
 * Author  : cunyu.fan
 * Title   : Omi Inspector
 * Desc    : Custom Unity Inspector and target/member metadata reflection model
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
    [CustomEditor(typeof(UnityEngine.MonoBehaviour), true)]
    public class MyInspector : UnityEditor.Editor
    {
        protected MyTargetInfo _TargetInfo;
        private string _SearchFilter = string.Empty;

        protected virtual void OnEnable()
        {
            if (target != null)
                _TargetInfo = new MyTargetInfo(target, serializedObject);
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
                    {
                        EditorGUILayout.PropertyField(scriptProp);
                    }
                }
            }

            foreach (var typeBox in targetType.GetCustomAttributes<TypeInfoBoxAttribute>(true))
            {
                EditorGUILayout.HelpBox(typeBox.Message, OmiMemberResolver.ToUnityMessageType(typeBox.InfoMessageType));
            }

            bool isSearchable = targetType.IsDefined(typeof(SearchableAttribute), true);
            if (isSearchable)
            {
                _SearchFilter = EditorGUILayout.TextField(_SearchFilter, EditorStyles.toolbarSearchField);
                EditorGUILayout.Space(2f);
            }

            OmiEditorGUI.SetActiveSearchFilter(isSearchable ? _SearchFilter : null);
            try
            {
                OmiEditorGUI.DrawGroup(_TargetInfo.Group, _TargetInfo);
            }
            finally
            {
                OmiEditorGUI.SetActiveSearchFilter(null);
            }

            serializedObject.ApplyModifiedProperties();
        }
    }

    [CanEditMultipleObjects]
    [CustomEditor(typeof(UnityEngine.ScriptableObject), true)]
    public class MyScriptableObjectInspector : MyInspector
    {
    }

    public sealed class MyTargetInfo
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
        private List<MyMemberInfo> _MemberList;
        private GroupNode _Group;

        public MyTargetInfo(UnityEngine.Object target, SerializedObject so)
        {
            Target = target;
            SerializedObject = so;
        }

        public GroupNode Group
        {
            get
            {
                if (_Group != null)
                    return _Group;

                List<MyMemberInfo> memberList = MemberList;
                _Group = new GroupNode(null);

                foreach (var member in memberList)
                {
                    string path = null;
                    int maxDepth = -1;
                    foreach (var attr in member.MemberInfo.GetCustomAttributes<GroupAttribute>())
                    {
                        _Group.AddChildWithAttribute(attr);
                        int depth = string.IsNullOrEmpty(attr.Path) ? 0 : attr.Path.Split('/').Length;
                        if (depth >= maxDepth)
                        {
                            maxDepth = depth;
                            path = attr.Path;
                        }
                    }
                    _Group.AddMember(path, member);
                }

                _Group.SortTree();
                return _Group;
            }
        }

        public List<MyMemberInfo> MemberList
        {
            get
            {
                if (_MemberList != null)
                    return _MemberList;

                _MemberList = _CreateMemberInfoList();
                return _MemberList;
            }
        }

        private List<MyMemberInfo> _CreateMemberInfoList()
        {
            var result = new List<MyMemberInfo>();
            int declIndex = 0;

            var hierarchy = new List<Type>();
            for (Type current = Target.GetType(); current != null && !_StopBaseTypes.Contains(current); current = current.BaseType)
            {
                hierarchy.Add(current);
            }
            hierarchy.Reverse();

            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.DeclaredOnly;
            foreach (var type in hierarchy)
            {
                foreach (var field in type.GetFields(flags))
                {
                    var memberInfo = MyMemberInfo.CreateMember(this, field, declIndex++);
                    if (memberInfo != null)
                        result.Add(memberInfo);
                }

                foreach (var prop in type.GetProperties(flags))
                {
                    var memberInfo = MyMemberInfo.CreateMember(this, prop, declIndex++);
                    if (memberInfo != null)
                        result.Add(memberInfo);
                }

                foreach (var method in type.GetMethods(flags))
                {
                    var memberInfo = MyMemberInfo.CreateMember(this, method, declIndex++);
                    if (memberInfo != null)
                        result.Add(memberInfo);
                }
            }

            return result;
        }
    }

    public abstract class MyMemberInfo
    {
        public readonly MyTargetInfo Target;
        public readonly MemberInfo MemberInfo;
        public readonly float Order;
        public readonly int DeclarationIndex;

        internal MyMemberInfo(MyTargetInfo target, MemberInfo memberInfo, int declarationIndex)
        {
            Target = target;
            MemberInfo = memberInfo;
            DeclarationIndex = declarationIndex;
            var orderAttr = memberInfo.GetCustomAttribute<PropertyOrderAttribute>();
            Order = orderAttr != null ? orderAttr.Order : 0f;
        }

        public string Name => MemberInfo.Name;

        public static MyMemberInfo CreateMember(MyTargetInfo targetInfo, MemberInfo member, int declarationIndex = 0)
        {
            if (member is FieldInfo fieldInfo)
            {
                if (fieldInfo.IsDefined(typeof(HideInInspector), true) && !fieldInfo.IsDefined(typeof(ShowInInspectorAttribute), true))
                    return null;

                var serializedProp = targetInfo.SerializedObject.FindProperty(fieldInfo.Name);
                if (serializedProp == null)
                {
                    var attr = fieldInfo.GetCustomAttribute<FormerlySerializedAsAttribute>();
                    if (attr != null)
                        serializedProp = targetInfo.SerializedObject.FindProperty(attr.oldName);
                }
                if (serializedProp != null)
                    return new MyFieldInfo(targetInfo, fieldInfo, serializedProp, declarationIndex);

                if (!fieldInfo.IsDefined(typeof(ShowInInspectorAttribute), true))
                    return null;
                return new MyFieldInfo(targetInfo, fieldInfo, null, declarationIndex);
            }
            else if (member is PropertyInfo propInfo)
            {
                if (propInfo.GetIndexParameters().Length > 0)
                    return null;
                if (!propInfo.IsDefined(typeof(ShowInInspectorAttribute), true))
                    return null;
                return new MyPropertyInfo(targetInfo, propInfo, declarationIndex);
            }
            else if (member is MethodInfo methodInfo)
            {
                if (!methodInfo.IsDefined(typeof(ButtonAttribute), true)
                    && !methodInfo.IsDefined(typeof(ButtonGroupAttribute), true)
                    && !methodInfo.IsDefined(typeof(OnInspectorGUIAttribute), true))
                    return null;
                return new MyMethodInfo(targetInfo, methodInfo, declarationIndex);
            }
            return null;
        }
    }

    public sealed class MyFieldInfo : MyMemberInfo
    {
        public readonly FieldInfo FieldInfo;
        public readonly SerializedProperty SerializedProperty;

        internal MyFieldInfo(MyTargetInfo target, FieldInfo fieldInfo, SerializedProperty prop, int declarationIndex)
            : base(target, fieldInfo, declarationIndex)
        {
            FieldInfo = fieldInfo;
            SerializedProperty = prop;
        }
    }

    public sealed class MyPropertyInfo : MyMemberInfo
    {
        public readonly PropertyInfo PropertyInfo;

        internal MyPropertyInfo(MyTargetInfo target, PropertyInfo propInfo, int declarationIndex)
            : base(target, propInfo, declarationIndex)
        {
            PropertyInfo = propInfo;
        }
    }

    public sealed class MyMethodInfo : MyMemberInfo
    {
        public readonly MethodInfo MethodInfo;

        internal MyMethodInfo(MyTargetInfo target, MethodInfo methodInfo, int declarationIndex)
            : base(target, methodInfo, declarationIndex)
        {
            MethodInfo = methodInfo;
        }
    }
}
