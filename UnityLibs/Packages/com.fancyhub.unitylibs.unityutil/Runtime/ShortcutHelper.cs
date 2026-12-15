/*************************************************************************************
 * Author  : cunyu.fan
 * Time    : 2025/8/8
 * Title   : 
 * Desc    : 
*************************************************************************************/

using System;
using System.Collections.Generic;
using UnityEngine;

namespace FH
{
    //记录当前的key 输入
    [System.Serializable]
    public class KeyCodeDetector_Legacy
    {
        public bool _Enable = false;
        private bool _LastEnable = false;
        private DateTime _StartTime;

        public List<KeyCode> _Result = new();
        
        [System.Diagnostics.Conditional("UNITY_EDITOR")]
        [System.Diagnostics.Conditional("ENABLE_LEGACY_INPUT_MANAGER")]
        public void Update()
        {
            if (!_Enable)
                return;

            if (!_LastEnable)
            {
                _LastEnable = true;
                _StartTime = DateTime.Now;
                _Result.Clear();
            }

            var dt = DateTime.Now - _StartTime;
            if (dt.TotalMilliseconds > 5000)
            {
                _Enable = false;
                _LastEnable = false;
                return;
            }

            foreach (var p in Enum.GetValues(typeof(KeyCode)))
            {
                if (Input.GetKeyDown((KeyCode)p))
                {
                    _Result.Add((KeyCode)p);
                }
            }
        }
    }

    [System.Serializable]
    public class InputActionDetector_InputSystem
    {
        public bool _Enable = false;
#if UNITY_EDITOR && ENABLE_INPUT_SYSTEM
        private bool _LastEnable = false;
        private DateTime _StartTime;
        public List<UnityEngine.InputSystem.InputActionReference> _Result = new();
        private readonly List<UnityEngine.InputSystem.InputAction> _ListeningActions = new();
#endif
        [System.Diagnostics.Conditional("UNITY_EDITOR")]
        [System.Diagnostics.Conditional("ENABLE_INPUT_SYSTEM")]
        public void Update()
        {
#if UNITY_EDITOR && ENABLE_INPUT_SYSTEM
            if (!_Enable)
            {
                Stop();
                return;
            }

            if (!_LastEnable)
            {
                _LastEnable = true;
                _StartTime = DateTime.Now;
                _Result.Clear();
                StartListening();
            }

            var dt = DateTime.Now - _StartTime;
            if (dt.TotalMilliseconds > 5000)
            {
                _Enable = false;
                Stop();
                return;
            }
#endif
        }

#if UNITY_EDITOR && ENABLE_INPUT_SYSTEM
        private void StartListening()
        {
            var seenActions = new HashSet<string>();
            foreach (var guid in UnityEditor.AssetDatabase.FindAssets("t:InputActionAsset"))
            {
                string path = UnityEditor.AssetDatabase.GUIDToAssetPath(guid);
                foreach (var asset in UnityEditor.AssetDatabase.LoadAllAssetsAtPath(path))
                {
                    if (!(asset is UnityEngine.InputSystem.InputActionReference reference) ||
                        (reference.hideFlags & HideFlags.HideInHierarchy) != 0 ||
                        reference.action == null ||
                        !seenActions.Add(path + ":" + reference.action.id))
                        continue;

                    var action = reference.action.Clone();
                    action.performed += _ =>
                    {
                        if (_Enable)
                            _Result.Add(reference);
                    };

                    try
                    {
                        action.Enable();
                        _ListeningActions.Add(action);
                    }
                    catch (Exception ex)
                    {
                        action.Dispose();
                        Debug.LogWarning($"Unable to monitor input action {reference.name}: {ex.Message}");
                    }
                }
            }
        }

        public void Stop()
        {
            _Enable = false;
            _LastEnable = false;
            foreach (var action in _ListeningActions)
            {
                action.Disable();
                action.Dispose();
            }
            _ListeningActions.Clear();
        }
#endif
    }

    public class ShortcutHelper : MonoBehaviour
    {
        
        [System.Serializable]
        public class ShortcutKeyCode_Legacy
        {
            public KeyCode[] KeyCodes;
            public UnityEngine.Events.UnityEvent Events;

            [System.Diagnostics.Conditional("ENABLE_LEGACY_INPUT_MANAGER")]
            public void Update()
            {
                if (KeyCodes == null || KeyCodes.Length == 0)
                    return;

                foreach (var p in KeyCodes)
                {
                    if (!Input.GetKeyDown(p))
                        return;
                }

                Events.Invoke();
            }
        }

        [System.Serializable]
        public class ShortcutTouchCount_Legacy
        {
            public int TouchCount;
            public UnityEngine.Events.UnityEvent Events;
            [System.Diagnostics.Conditional("ENABLE_LEGACY_INPUT_MANAGER")]
            public void Update()
            {
                if (TouchCount <= 0)
                    return;
                if (Input.touchCount == TouchCount)
                    Events.Invoke();
            }
        }

#if ENABLE_INPUT_SYSTEM
        [System.Serializable]
        public class Shortcut_InputSystem
        {
            public UnityEngine.InputSystem.InputActionReference Action;
            public UnityEngine.Events.UnityEvent Events;

            private UnityEngine.InputSystem.InputAction _action;

            internal void Enable()
            {
                if (_action != null || Action == null || Action.action == null)
                    return;

                // 独立启停，避免影响其他使用同一 Input Action 的对象。
                _action = Action.action.Clone();
                _action.performed += OnPerformed;
                _action.Enable();
            }

            internal void Disable()
            {
                if (_action == null)
                    return;

                _action.performed -= OnPerformed;
                _action.Disable();
                _action.Dispose();
                _action = null;
            }

            private void OnPerformed(UnityEngine.InputSystem.InputAction.CallbackContext context)
            {
                Events?.Invoke();
            }
        }
#endif

        public KeyCodeDetector_Legacy Legacy_KeyCodeDetector;
        public List<ShortcutKeyCode_Legacy> Legacy_ShortcutKeyCodes = new();
        public List<ShortcutTouchCount_Legacy> Legacy_ShortcutTouchCounts = new();

        [UnityEngine.Space(10)]
        public InputActionDetector_InputSystem InputSystem_ActionInputDetector;
#if ENABLE_INPUT_SYSTEM
        public List<Shortcut_InputSystem> InputSystem_Shortcuts = new();
        private readonly List<Shortcut_InputSystem> _ActiveInputSystemShortcuts = new();

        private void OnEnable()
        {
            foreach (var shortcut in InputSystem_Shortcuts)
            {
                if (shortcut == null)
                    continue;

                shortcut.Enable();
                _ActiveInputSystemShortcuts.Add(shortcut);
            }
        }

        private void OnDisable()
        {
#if UNITY_EDITOR
            InputSystem_ActionInputDetector?.Stop();
#endif
            foreach (var shortcut in _ActiveInputSystemShortcuts)
                shortcut.Disable();

            _ActiveInputSystemShortcuts.Clear();
        }
#endif

        public void Update()
        {
            Legacy_KeyCodeDetector?.Update();
            foreach (var p in Legacy_ShortcutKeyCodes)
            {
                p.Update();
            }

            foreach (var p in Legacy_ShortcutTouchCounts)
            {
                p.Update();
            }

            InputSystem_ActionInputDetector?.Update();

        }
    }
}
