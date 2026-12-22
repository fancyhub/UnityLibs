/*************************************************************************************
 * Author  : cunyu.fan
 * Title   : Omi Editor Window
 * Desc    : Odin-style EditorWindow base class that renders itself with Omi attributes
*************************************************************************************/

using UnityEditor;
using UnityEngine;

namespace FH.Omi.Editor
{
    public abstract class OmiEditorWindow : EditorWindow
    {
        private SerializedObject _SerializedObject;
        private OmiTargetInfo _TargetInfo;
        private Vector2 _ScrollPos;

        protected virtual float WindowPadding => 8f;
        protected virtual bool UseScrollView => true;

        protected virtual void OnEnable()
        {
            RebuildTargetInfo();
        }

        protected void RebuildTargetInfo()
        {
            _SerializedObject = new SerializedObject(this);
            _TargetInfo = new OmiTargetInfo(this, _SerializedObject);
        }

        protected virtual void OnGUI()
        {
            if (_SerializedObject == null || _TargetInfo == null)
                RebuildTargetInfo();

            if (UseScrollView)
                _ScrollPos = EditorGUILayout.BeginScrollView(_ScrollPos);

            using (new EditorGUILayout.VerticalScope(new GUIStyle { padding = new RectOffset((int)WindowPadding, (int)WindowPadding, (int)WindowPadding, (int)WindowPadding) }))
            {
                OnBeginDrawEditors();
                DrawOmiWindowContent();
                OnEndDrawEditors();
            }

            if (UseScrollView)
                EditorGUILayout.EndScrollView();
        }

        protected virtual void DrawOmiWindowContent()
        {
            _SerializedObject.Update();
            OmiEditorGUI.DrawGroup(_TargetInfo.RootGroup, _TargetInfo);
            _SerializedObject.ApplyModifiedProperties();
        }

        protected virtual void OnBeginDrawEditors() { }
        protected virtual void OnEndDrawEditors() { }

        public static OmiObjectInspectorWindow InspectObject(UnityEngine.Object target, string title = null)
        {
            return OmiObjectInspectorWindow.Open(target, title);
        }
    }

    public sealed class OmiObjectInspectorWindow : EditorWindow
    {
        private UnityEngine.Object _Target;
        private SerializedObject _SerializedObject;
        private OmiTargetInfo _TargetInfo;
        private Vector2 _ScrollPos;

        public static OmiObjectInspectorWindow Open(UnityEngine.Object target, string title = null)
        {
            var window = CreateInstance<OmiObjectInspectorWindow>();
            window.titleContent = new GUIContent(string.IsNullOrEmpty(title) ? (target != null ? target.name : "Omi Inspector") : title);
            window.SetTarget(target);
            window.Show();
            return window;
        }

        public void SetTarget(UnityEngine.Object target)
        {
            _Target = target;
            if (_Target != null)
            {
                _SerializedObject = new SerializedObject(_Target);
                _TargetInfo = new OmiTargetInfo(_Target, _SerializedObject);
            }
            else
            {
                _SerializedObject = null;
                _TargetInfo = null;
            }
        }

        private void OnGUI()
        {
            if (_Target == null || _SerializedObject == null || _TargetInfo == null)
            {
                EditorGUILayout.HelpBox("Target object is null or destroyed.", MessageType.Info);
                return;
            }

            _ScrollPos = EditorGUILayout.BeginScrollView(_ScrollPos);
            using (new EditorGUILayout.VerticalScope(new GUIStyle { padding = new RectOffset(8, 8, 8, 8) }))
            {
                _SerializedObject.Update();
                OmiEditorGUI.DrawGroup(_TargetInfo.RootGroup, _TargetInfo);
                _SerializedObject.ApplyModifiedProperties();
            }
            EditorGUILayout.EndScrollView();
        }
    }
}
