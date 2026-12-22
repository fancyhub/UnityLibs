/*************************************************************************************
 * Author  : cunyu.fan
 * Time    : 2023/11/22
 * Title   : 
 * Desc    : 
*************************************************************************************/

using System;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace FH
{
    [Serializable]
    public struct AssetPath<T> : IEquatable<AssetPath<T>> where T : UnityEngine.Object
    {
        public string Path;

        public bool Equals(AssetPath<T> other)
        {
            return Path == other.Path;
        }

        //public static implicit operator string(ResPath<T> a) { return a.Path; }

#if UNITY_EDITOR
        public bool EdSet(T obj)
        {
            if (obj == null)
            {
                Path = string.Empty;
                return true;
            }

            Path = UnityEditor.AssetDatabase.GetAssetPath(obj);
            return string.IsNullOrEmpty(Path);
        }

        public bool EdIsMissing()
        {
            if (string.IsNullOrEmpty(Path))
                return false;
            return UnityEditor.AssetDatabase.LoadAssetAtPath<T>(Path) == null;
        }

        public T EdLoad()
        {
            if (string.IsNullOrEmpty(Path))
                return null;
            return UnityEditor.AssetDatabase.LoadAssetAtPath<T>(Path);
        }
#endif
    }

    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property, Inherited = true, AllowMultiple = false)]
    public sealed class AssetPathAttribute : UnityEngine.PropertyAttribute
    {
        public readonly bool FullAssetPath;
        public readonly System.Type UnityType;
        public AssetPathAttribute(System.Type unityType, bool full_asset_path = false)
        {
            FullAssetPath = full_asset_path;
            UnityType = unityType;
        }
    }



#if UNITY_EDITOR
    [CustomPropertyDrawer(typeof(AssetPath<>), true)]
    public class AssetPathTDrawer : PropertyDrawer
    {
        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            Type type_ref = fieldInfo.FieldType;
            if (typeof(System.Collections.IList).IsAssignableFrom(type_ref))
            {
                if (type_ref.IsArray)
                    type_ref = type_ref.GetElementType();
                else
                    type_ref = type_ref.GetGenericArguments()[0];
            }

            Type tar_type = type_ref.GetGenericArguments()[0];
            SerializedProperty prop = property.FindPropertyRelative("Path");
            string path = prop.stringValue;

            UnityEngine.Object cur_obj = AssetDatabase.LoadAssetAtPath(path, tar_type);
            UnityEngine.Object new_obj = cur_obj;
            if (label == null)
                new_obj = EditorGUI.ObjectField(position, cur_obj, tar_type, false);
            else
                new_obj = EditorGUI.ObjectField(position, label, cur_obj, tar_type, false);

            if (new_obj == cur_obj)
                return;
            if (new_obj == null)
            {
                prop.stringValue = string.Empty;
            }
            else
            {
                prop.stringValue = AssetDatabase.GetAssetPath(new_obj);
            }
        }
    }


#if UNITY_EDITOR && ODIN_INSPECTOR
    public class OdinAssetPathDrawer<T> : Sirenix.OdinInspector.Editor.OdinValueDrawer<AssetPath<T>> where T : UnityEngine.Object
    {
        protected override void DrawPropertyLayout(GUIContent label)
        {
            Rect rect = EditorGUILayout.GetControlRect();

            AssetPath<T> selfVal = ValueEntry.SmartValue;
            Type tar_type = selfVal.GetType().GetGenericArguments()[0];

            T old_obj = selfVal.EdLoad();
            UnityEngine.Object new_obj = old_obj;
            if (label != null)
            {
                new_obj = EditorGUI.ObjectField(rect, label, old_obj, tar_type, false);
            }
            else
                new_obj = EditorGUI.ObjectField(rect, old_obj, tar_type, false);

            if (old_obj != new_obj)
            {
                selfVal.EdSet((T)new_obj);
                ValueEntry.SmartValue = selfVal;
            }
        }
    }
#endif


    [CustomPropertyDrawer(typeof(AssetPathAttribute))]
    public class AssetPathPropertyDrawer : PropertyDrawer
    {
        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            Type type_ref = fieldInfo.FieldType;
            if (type_ref != typeof(string))
                return;

            var attris = fieldInfo.GetCustomAttributes(typeof(AssetPathAttribute), false);
            if (attris.Length < 1)
                return;
            var assetPathAttri = attris[0] as AssetPathAttribute;
            if (assetPathAttri == null || assetPathAttri.UnityType == null)
                return;



            string now_path = property.stringValue;

            UnityEngine.Object cur_obj = null;
            if (!string.IsNullOrEmpty(now_path))
            {
                if (assetPathAttri.FullAssetPath)
                    cur_obj = AssetDatabase.LoadAssetAtPath(now_path, assetPathAttri.UnityType);
                else
                    cur_obj = Resources.Load(now_path, assetPathAttri.UnityType);
            }

            UnityEngine.Object new_obj = cur_obj;
            if (label == null)
                new_obj = EditorGUI.ObjectField(position, cur_obj, assetPathAttri.UnityType, false);
            else
                new_obj = EditorGUI.ObjectField(position, label, cur_obj, assetPathAttri.UnityType, false);

            if (new_obj == cur_obj)
                return;
            if (new_obj == null)
            {
                property.stringValue = string.Empty;

            }
            else
            {
                string new_path = AssetDatabase.GetAssetPath(new_obj);
                if (assetPathAttri.FullAssetPath)
                    property.stringValue = new_path;
                else
                {
                    property.stringValue = FileUtil.FullAssetPath2ResourcePath(new_path, string.Empty);
                }
            }

        }
    }
#endif
}