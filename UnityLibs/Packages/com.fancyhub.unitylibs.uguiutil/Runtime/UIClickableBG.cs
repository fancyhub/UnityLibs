/*************************************************************************************
 * Author  : cunyu.fan
 * Time    : 2021/8/10 
 * Title   : 
 * Desc    : 
*************************************************************************************/


using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;


namespace FH.UI
{
    [RequireComponent(typeof(UnityEngine.UI.Graphic))]
    public sealed class UIClickableBG : MonoBehaviour, IPointerClickHandler
    {
        public enum EMode
        {
            PassThrough,
            Block,
        }

        public EMode Mode = EMode.PassThrough;
        public RectTransform ContentForPassThrough;

        public Action OnClick;


        private UnityEngine.UI.Graphic _Target;
        private Coroutine _PassThroughCoroutine;
#if ENABLE_INPUT_SYSTEM
        private bool _EnhancedTouchEnabled;
#endif


        private void OnEnable()
        {
            if (_Target == null)
                _Target = GetComponent<UnityEngine.UI.Graphic>();

            if (_Target == null)
                return;
            _Target.raycastTarget = Mode == EMode.Block;

            _StopPassThroughRoutine();

            if (Mode == EMode.PassThrough)
            {
#if ENABLE_INPUT_SYSTEM
                UnityEngine.InputSystem.EnhancedTouch.EnhancedTouchSupport.Enable();
                _EnhancedTouchEnabled = true;
#endif
                _PassThroughCoroutine = StartCoroutine(_PassThroughRoutine());
            }
        }

        private void OnDisable()
        {
            _StopPassThroughRoutine();
        }

        private void _StopPassThroughRoutine()
        {
            if (_PassThroughCoroutine != null)
            {
                var t = _PassThroughCoroutine;
                _PassThroughCoroutine = null;
                StopCoroutine(t);
            }
#if ENABLE_INPUT_SYSTEM
            if (_EnhancedTouchEnabled)
            {
                _EnhancedTouchEnabled = false;
                UnityEngine.InputSystem.EnhancedTouch.EnhancedTouchSupport.Disable();
            }
#endif
        }

        void IPointerClickHandler.OnPointerClick(PointerEventData eventData)
        {
            if (Mode != EMode.Block ||
                eventData.button != PointerEventData.InputButton.Left)
                return;

            if (_CheckClickPointOutOfCotent(ContentForPassThrough, eventData.position))
                OnClick?.Invoke();
        }

        private IEnumerator _PassThroughRoutine()
        {
            // 跳过启用当帧，避免打开 Tips 的输入立即将它关闭。
            yield return null;

            while (true)
            {
                _CheckPassThroughInput();

                yield return null;
            }
        }

        private void _CheckPassThroughInput()
        {
#if ENABLE_INPUT_SYSTEM
            var touches = UnityEngine.InputSystem.EnhancedTouch.Touch.activeTouches;
            if (touches.Count > 0)
            {
                for (int i = 0; i < touches.Count; i++)
                {
                    var touch = touches[i];
                    if (touch.phase != UnityEngine.InputSystem.TouchPhase.Began)
                        continue;

                    if (_CheckClickPointOutOfCotent(ContentForPassThrough, touch.screenPosition))
                    {
                        OnClick?.Invoke();
                        return;
                    }
                }
            }
            else
            {
                var mouse = UnityEngine.InputSystem.Mouse.current;
                if (mouse == null)
                    return;
                if (!mouse.leftButton.wasPressedThisFrame)
                    return;
                if (_CheckClickPointOutOfCotent(ContentForPassThrough, mouse.position.ReadValue()))
                {
                    OnClick?.Invoke();
                }
            }
#else
            if (Input.touchCount > 0)
            {
                for (int i = 0; i < Input.touchCount; i++)
                {
                    var touch = Input.GetTouch(i);
                    if (touch.phase == TouchPhase.Began && _CheckClickPointOutOfCotent(ContentForPassThrough,touch.position))
                    {
                        OnClick?.Invoke();
                        return;
                    }
                }
            }
            else if (Input.GetMouseButtonDown(0) && _CheckClickPointOutOfCotent(ContentForPassThrough,Input.mousePosition))
            {
                OnClick?.Invoke();
            }
#endif
        }

        private static bool _CheckClickPointOutOfCotent(RectTransform content, Vector2 position)
        {
            if (content == null)
                return true;

            var canvas = content.GetComponentInParent<Canvas>();

            Camera eventCamera = null;
            if (canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay)
            {
                eventCamera = canvas.worldCamera;
            }
            return !RectTransformUtility.RectangleContainsScreenPoint(content, position, eventCamera);
        }
    }
}
