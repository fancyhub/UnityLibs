/*************************************************************************************
 * Author  : cunyu.fan
 * Time    : 2026/12/17
 * Title   : 
 * Desc    : 
*************************************************************************************/

using UnityEditor;
using UnityEngine;

namespace FH.BatchUI.Editor
{
    [CustomPropertyDrawer(typeof(LayerDefinition))]
    internal sealed class BatchLayerDrawer : PropertyDrawer
    {
        public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
        {
            int lines = property.isExpanded ? 5 : 1;
            return lines * EditorGUIUtility.singleLineHeight + (lines - 1) * EditorGUIUtility.standardVerticalSpacing;
        }

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            EditorGUI.BeginProperty(position, label, property);
            float line = EditorGUIUtility.singleLineHeight;
            float step = line + EditorGUIUtility.standardVerticalSpacing;
            Rect row = new Rect(position.x, position.y, position.width, line);
            property.isExpanded = EditorGUI.Foldout(row, property.isExpanded, label, true);
            if (property.isExpanded)
            {
                ++EditorGUI.indentLevel;
                row.y += step;
                EditorGUI.PropertyField(row, property.FindPropertyRelative("m_Name"));
                row.y += step;
                SerializedProperty type = property.FindPropertyRelative("m_LayerType");
                EditorGUI.PropertyField(row, type);
                row.y += step;
                EditorGUI.PropertyField(row, property.FindPropertyRelative("m_Material"));
                row.y += step;
                if (!type.hasMultipleDifferentValues)
                {
                    bool isFont = type.intValue == (int)LayerType.Font;
                    SerializedProperty settings = property.FindPropertyRelative(isFont ? "m_FontSettings" : "m_AtlasSettings");
                    EditorGUI.PropertyField(row, settings.FindPropertyRelative(isFont ? "m_Font" : "m_Atlas"));
                }
                --EditorGUI.indentLevel;
            }
            EditorGUI.EndProperty();
        }
    }
}
