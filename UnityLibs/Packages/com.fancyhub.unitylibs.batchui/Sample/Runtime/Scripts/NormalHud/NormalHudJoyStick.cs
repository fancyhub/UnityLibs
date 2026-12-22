/*************************************************************************************
 * Author  : cunyu.fan
 * Time    : 2026/12/18
 * Title   : 
 * Desc    : 
*************************************************************************************/
using System;
using UnityEngine;
using UnityEngine.EventSystems;


namespace FH.BatchUI.Sample.Normal
{
    [Serializable]
    public struct JoyStickInput
    {
        public static readonly JoyStickInput None = new JoyStickInput();

        public float Value; //0-1
        public Vector2 Dir; //Normalized

        public bool IsValid()
        {
            return Value > 0;
        }
    }

    public class NormalHudJoyStick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public RectTransform JoyStickPanel;
        public RectTransform Arrow;
        public RectTransform Anchor;
        [Range(0f, 1f)]
        public float PanelRepositionThreshold = 0.75f;

        [SerializeField] private JoyStickInput _InputValue;
        private RectTransform _PanelParent;
        private RectTransform _Area;
        private Vector3 _InitialPanelPosition;
        private Vector2 _InitialAnchorPosition;
        private Quaternion _InitialArrowRotation;
        private int _ActivePointerId;
        private InputSource _ActiveInputSource;

        private enum InputSource
        {
            None,
            Pointer,
            Keyboard,
        }

        public JoyStickInput GetInput()
        {
            return _InputValue;
        }

        private void Awake()
        {
            _Area = transform as RectTransform;
            if (JoyStickPanel != null)
            {
                _PanelParent = JoyStickPanel.parent as RectTransform;
                _InitialPanelPosition = JoyStickPanel.localPosition;
            }
            if (Anchor != null)
                _InitialAnchorPosition = Anchor.anchoredPosition;
            if (Arrow != null)
            {
                _InitialArrowRotation = Arrow.localRotation;
                Arrow.gameObject.SetActive(false);
            }
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_ActiveInputSource != InputSource.None ||
                eventData.button != PointerEventData.InputButton.Left ||
                JoyStickPanel == null || _PanelParent == null || Anchor == null)
                return;

            if (_Area != null && !RectTransformUtility.RectangleContainsScreenPoint(
                    _Area, eventData.position, eventData.pressEventCamera))
                return;

            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    _PanelParent, eventData.position, eventData.pressEventCamera, out var pointerPosition))
                return;

            Vector2 panelPosition = JoyStickPanel.localPosition;
            Vector2 pressOffset = pointerPosition - panelPosition;
            float repositionDistance = _GetMaxAnchorOffset() * Mathf.Clamp01(PanelRepositionThreshold);
            if (pressOffset.magnitude > repositionDistance)
            {
                JoyStickPanel.localPosition = new Vector3(
                    pointerPosition.x, pointerPosition.y, _InitialPanelPosition.z);
                pressOffset = Vector2.zero;
            }

            _ActiveInputSource = InputSource.Pointer;
            _ActivePointerId = eventData.pointerId;
            if (Arrow != null)
            {
                Arrow.localRotation = _InitialArrowRotation;
                Arrow.gameObject.SetActive(true);
            }
            _SetInputOffset(pressOffset);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (_ActiveInputSource != InputSource.Pointer || eventData.pointerId != _ActivePointerId ||
                JoyStickPanel == null || Anchor == null || _PanelParent == null)
                return;

            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    _PanelParent, eventData.position, eventData.pressEventCamera, out var pointerPosition))
                return;

            Vector2 panelPosition = JoyStickPanel.localPosition;
            _SetInputOffset(pointerPosition - panelPosition);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (_ActiveInputSource == InputSource.Pointer && eventData.pointerId == _ActivePointerId)
                _ResetInput();
        }

        private void Update()
        {
            if (_ActiveInputSource == InputSource.Pointer)
                return;

            Vector2 keyboardDirection = _GetKeyboardDirection();
            if (_ActiveInputSource == InputSource.None)
            {
                if (!_IsDirectionKeyHeld() || !_WasDirectionKeyPressedThisFrame())
                    return;

                _ActiveInputSource = InputSource.Keyboard;
                if (Arrow != null)
                    Arrow.gameObject.SetActive(true);
            }

            if (_ActiveInputSource != InputSource.Keyboard)
                return;

            if (!_IsDirectionKeyHeld())
            {
                _ResetInput();
                return;
            }

            float maxOffset = _GetMaxAnchorOffset();
            if (keyboardDirection.sqrMagnitude > 1f)
                keyboardDirection.Normalize();
            _SetInputOffset(keyboardDirection * maxOffset);
        }

        private static Vector2 _GetKeyboardDirection()
        {
            float x = 0f;
            float y = 0f;
            if (Input.GetKey(KeyCode.A)) x -= 1f;
            if (Input.GetKey(KeyCode.D)) x += 1f;
            if (Input.GetKey(KeyCode.S)) y -= 1f;
            if (Input.GetKey(KeyCode.W)) y += 1f;
            return new Vector2(x, y);
        }

        private static bool _WasDirectionKeyPressedThisFrame()
        {
            return Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.D) ||
                   Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.W);
        }

        private static bool _IsDirectionKeyHeld()
        {
            return Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.D) ||
                   Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.W);
        }

        private float _GetMaxAnchorOffset()
        {
            if (JoyStickPanel == null || Anchor == null)
                return 0f;

            Rect panelRect = JoyStickPanel.rect;
            Rect anchorRect = Anchor.rect;
            float panelRadius = Mathf.Min(panelRect.width, panelRect.height) * 0.5f;
            float anchorRadius = Mathf.Max(anchorRect.width, anchorRect.height) * 0.5f;
            return Mathf.Max(0f, panelRadius - anchorRadius);
        }

        private void _SetInputOffset(Vector2 offset)
        {
            float maxOffset = _GetMaxAnchorOffset();
            Vector2 clampedOffset = maxOffset > 0f
                ? Vector2.ClampMagnitude(offset, maxOffset)
                : Vector2.zero;

            Anchor.anchoredPosition = _InitialAnchorPosition + clampedOffset;
            float distance = clampedOffset.magnitude;
            Vector2 direction = distance > Mathf.Epsilon ? clampedOffset / distance : Vector2.zero;
            _InputValue = new JoyStickInput
            {
                Value = maxOffset > 0f ? distance / maxOffset : 0f,
                Dir = direction,
            };

            if (Arrow != null)
            {
                if (direction != Vector2.zero)
                {
                    float angle = Vector2.SignedAngle(Vector2.up, direction);
                    Arrow.localRotation = _InitialArrowRotation * Quaternion.Euler(0f, 0f, angle);
                }
                else
                {
                    Arrow.localRotation = _InitialArrowRotation;
                }
            }
        }

        private void _ResetInput()
        {
            _ActiveInputSource = InputSource.None;
            _InputValue = JoyStickInput.None;
            if (JoyStickPanel != null)
                JoyStickPanel.localPosition = _InitialPanelPosition;
            if (Anchor != null)
                Anchor.anchoredPosition = _InitialAnchorPosition;
            if (Arrow != null)
            {
                Arrow.localRotation = _InitialArrowRotation;
                Arrow.gameObject.SetActive(false);
            }
        }

        private void OnDisable()
        {
            _ResetInput();
        }
    }
}
