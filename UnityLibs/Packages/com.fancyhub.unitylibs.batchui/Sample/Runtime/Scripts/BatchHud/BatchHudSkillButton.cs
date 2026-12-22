/*************************************************************************************
 * Author  : cunyu.fan
 * Time    : 2026/12/18
 * Title   : 
 * Desc    : 
*************************************************************************************/
using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FH.BatchUI.Sample.Batch
{
    /// <summary>
    /// A visual and pointer-input sample for the primary attack button. Game code decides
    /// whether a release casts a skill, cancels it, or displays an unavailable hint.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class BatchHudSkillButton : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        [SerializeField] private BatchImage m_Icon;
        [SerializeField] private BatchImage m_DisabledOverlay;
        [SerializeField] private BatchImage m_BanOverlay;
        [SerializeField] private RectTransform m_AimBackground;
        [SerializeField] private RectTransform m_AimKnob;
        [SerializeField, Min(0f)] private float m_AimHoldSeconds = 0.25f;
        [SerializeField, Min(0f)] private float m_AimMoveThreshold = 24f;
        [SerializeField] private Color m_PressedIconColor = new Color(0.75f, 0.75f, 0.75f, 1f);
        [SerializeField] private bool m_AimEnabled = true;
        [SerializeField] private bool m_Disabled;
        [SerializeField] private bool m_Banned;

        private RectTransform m_RectTransform;
        private Color m_NormalIconColor;
        private int m_PointerId = int.MinValue;
        private Vector2 m_StartLocalPosition;
        private Vector2 m_CurrentLocalPosition;
        private float m_PressStartTime;
        private bool m_Aiming;
        private Vector2 m_AimDirection;

        public bool isPressed => m_PointerId != int.MinValue;
        public bool isAiming => m_Aiming;
        public Vector2 aimDirection => m_AimDirection;
        public bool isDisabled => m_Disabled;
        public bool isBanned => m_Banned;

        public event Action<BatchHudSkillButton> Pressed;
        /// <summary>Arguments: button, released inside touch area, was aiming, aim direction.</summary>
        public event Action<BatchHudSkillButton, bool, bool, Vector2> Released;
        public event Action<BatchHudSkillButton, Vector2> AimChanged;

        private void Awake()
        {
            m_RectTransform = (RectTransform)transform;
            if (m_Icon != null) m_NormalIconColor = m_Icon.color;
            ResetVisuals();
        }

        private void Update()
        {
            if (isPressed && !m_Aiming && CanAim() &&
                Time.unscaledTime - m_PressStartTime >= m_AimHoldSeconds)
                BeginAim();
        }

        public void SetIcon(Sprite sprite)
        {
            if (m_Icon != null) m_Icon.sprite = sprite;
        }

        public void SetDisabled(bool value)
        {
            if (m_Disabled == value) return;
            m_Disabled = value;
            if (value) StopAim();
            SetOverlay(m_DisabledOverlay, value);
        }

        public void SetBanned(bool value)
        {
            if (m_Banned == value) return;
            m_Banned = value;
            if (value) StopAim();
            SetOverlay(m_BanOverlay, value);
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (isPressed || eventData.button != PointerEventData.InputButton.Left ||
                !TryGetLocalPosition(eventData, out Vector2 localPosition)) return;

            m_PointerId = eventData.pointerId;
            m_StartLocalPosition = localPosition;
            m_CurrentLocalPosition = localPosition;
            m_PressStartTime = Time.unscaledTime;
            if (m_Icon != null) m_Icon.color = m_PressedIconColor;
            Pressed?.Invoke(this);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (!isPressed || eventData.pointerId != m_PointerId ||
                !TryGetLocalPosition(eventData, out m_CurrentLocalPosition)) return;

            Vector2 offset = m_CurrentLocalPosition - m_StartLocalPosition;
            if (!m_Aiming && CanAim() && offset.sqrMagnitude >= m_AimMoveThreshold * m_AimMoveThreshold)
                BeginAim();
            if (m_Aiming) UpdateAim(offset);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (!isPressed || eventData.pointerId != m_PointerId) return;
            if (TryGetLocalPosition(eventData, out Vector2 localPosition))
            {
                m_CurrentLocalPosition = localPosition;
                if (m_Aiming) UpdateAim(localPosition - m_StartLocalPosition);
            }
            bool inside = RectTransformUtility.RectangleContainsScreenPoint(
                m_RectTransform, eventData.position, eventData.pressEventCamera);
            Released?.Invoke(this, inside, m_Aiming, m_AimDirection);
            ResetVisuals();
        }

        private bool CanAim() => m_AimEnabled && !m_Disabled && !m_Banned &&
                                 m_AimBackground != null && m_AimKnob != null;

        private bool TryGetLocalPosition(PointerEventData eventData, out Vector2 position)
        {
            return RectTransformUtility.ScreenPointToLocalPointInRectangle(
                m_RectTransform, eventData.position, eventData.pressEventCamera, out position);
        }

        private void BeginAim()
        {
            if (!CanAim()) return;
            m_Aiming = true;
            m_AimBackground.gameObject.SetActive(true);
            m_AimKnob.gameObject.SetActive(true);
            UpdateAim(m_CurrentLocalPosition - m_StartLocalPosition);
        }

        private void UpdateAim(Vector2 offset)
        {
            float radius = Mathf.Max(0f,
                (Mathf.Min(m_AimBackground.rect.width, m_AimBackground.rect.height) -
                 Mathf.Max(m_AimKnob.rect.width, m_AimKnob.rect.height)) * 0.5f);
            Vector2 clamped = Vector2.ClampMagnitude(offset, radius);
            m_AimKnob.anchoredPosition = clamped;
            Vector2 direction = clamped.sqrMagnitude > 0.0001f ? clamped.normalized : Vector2.zero;
            if (direction != m_AimDirection)
            {
                m_AimDirection = direction;
                AimChanged?.Invoke(this, direction);
            }
        }

        private void StopAim()
        {
            m_Aiming = false;
            m_AimDirection = Vector2.zero;
            if (m_AimBackground != null) m_AimBackground.gameObject.SetActive(false);
            if (m_AimKnob != null)
            {
                m_AimKnob.anchoredPosition = Vector2.zero;
                m_AimKnob.gameObject.SetActive(false);
            }
        }

        private void ResetVisuals()
        {
            m_PointerId = int.MinValue;
            StopAim();
            if (m_Icon != null) m_Icon.color = m_NormalIconColor;
            SetOverlay(m_DisabledOverlay, m_Disabled);
            SetOverlay(m_BanOverlay, m_Banned);
        }

        private static void SetOverlay(BatchImage image, bool visible)
        {
            if (image != null) image.gameObject.SetActive(visible);
        }

        private void OnDisable() => ResetVisuals();
    }
}
