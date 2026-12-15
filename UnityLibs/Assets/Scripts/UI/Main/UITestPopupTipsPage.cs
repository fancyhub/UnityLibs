using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using FH;
using FH.UI;
using System;

namespace Game
{
    public class UITestPopupTipsPage : UIPageBase<UITestPopupTipsView>
    {
        protected override void OnUI2Open()
        {
            base.OnUI2Open();
            BaseView._BtnClose.OnClick = this.UIClose;

            foreach (var p in BaseView._BtnShowTip_list)
            {
                if (p != null)
                    p.OnClick2 = _ShowTips;
            }

            BaseView._Img.gameObject.AddComponent<UIDragImage>();
        }

        private void _ShowTips(UIButtonView button)
        {
            var subPage = UIMgr.OpenUI<UIPopupTipPage>(EUIPageGroupChannel.Free, true, false, EUIViewLayer.Dialog);
            PtrList += subPage;
            subPage.SetContent(button.SelfRootTran);
        }

        public class UIDragImage : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
        {
            private RectTransform _image;
            private RectTransform _parent;
            private Vector2 _startPointer;
            private Vector2 _startPosition;
            private int _pointerId;
            private bool _dragging;

            public void OnBeginDrag(PointerEventData eventData)
            {
                if (_dragging || eventData.button != PointerEventData.InputButton.Left)
                    return;

                _image = transform as RectTransform;
                _parent = _image != null ? _image.parent as RectTransform : null;
                if (_parent == null || !RectTransformUtility.ScreenPointToLocalPointInRectangle(
                        _parent, eventData.pressPosition, eventData.pressEventCamera, out _startPointer))
                    return;

                _startPosition = _image.anchoredPosition;
                _pointerId = eventData.pointerId;
                _dragging = true;
            }

            public void OnDrag(PointerEventData eventData)
            {
                if (!_dragging || eventData.pointerId != _pointerId)
                    return;

                if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                        _parent, eventData.position, eventData.pressEventCamera, out var pointer))
                    _image.anchoredPosition = _startPosition + pointer - _startPointer;
            }

            public void OnEndDrag(PointerEventData eventData)
            {
                if (_dragging && eventData.pointerId == _pointerId)
                    _dragging = false;
            }

            private void OnDisable()
            {
                _dragging = false;
            }
        }
    }


    public class UIPopupTipPage : UIPageBase<UIPopupTipView>
    {
        private RectTransform _Target;
        public void SetContent(RectTransform target)
        {
            _Target = target;
            RefreshPos();
        }

        private void RefreshPos()
        {
            if (_Target == null || BaseView == null || BaseView._Content == null)
                return;

            UnityEngine.UI.LayoutRebuilder.ForceRebuildLayoutImmediate(BaseView._Content);
            RectTransformExt.RefreshPopoverPosition(_Target, BaseView._Content);
        }

        protected override void OnUI2Open()
        {
            base.OnUI2Open();

            int count = UnityEngine.Random.Range(1, 10);
            for (int i = 0; i < count; i++)
            {
                var item = CreateView<UIPopupTiIptemView>(BaseView._Content);
                PtrList += item;
            }

            BaseView._BG.OnClick = UIClose;

            RefreshPos();
        }
    }
}
