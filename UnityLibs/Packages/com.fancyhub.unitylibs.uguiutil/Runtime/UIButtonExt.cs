/*************************************************************************************
 * Author  : cunyu.fan
 * Time    : 2026/12/22
 * Title   : 
 * Desc    : 
*************************************************************************************/

using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace FH.UI
{
    public static class UIButtonExt
    {
        public static void ExSetPreChecker(this UnityEngine.UI.Button self, Func<bool> pre_checker)
        {
            if (self == null)
                return;
            UIClickWrapper.SetPreChecker(self, pre_checker);
        }

        public static void ExSetClickCallBack(this UnityEngine.UI.Button self, UnityEngine.Events.UnityAction call_back)
        {
            if (self == null)
                return;
            UIClickWrapper.SetClickCallBack(self, call_back, false);
        }

        public static void ExSetClickCallBack(this UnityEngine.UI.Button self, UnityEngine.Events.UnityAction call_back, bool use_cd)
        {
            if (self == null)
                return;
            UIClickWrapper.SetClickCallBack(self, call_back, use_cd);
        }

        public static void ExSetClickCallBack(this UnityEngine.UI.Button self, UnityEngine.Events.UnityAction call_back, float click_cd_time)
        {
            if (self == null)
                return;
            UIClickWrapper.SetClickCallBack(self, call_back, click_cd_time);
        }


        internal sealed class UIClickWrapper : MonoBehaviour, UnityEngine.EventSystems.IPointerClickHandler, IDynamicComponent
        {
            private const float DefaultClickCDTime = 0.5f;//

            private Selectable _SelectableTarget;
            private Func<bool> _PreChecker = null;
            public UnityEngine.Events.UnityAction _Action;

            public float _ClickCDTime = DefaultClickCDTime;//500毫秒
            private double _NextClickTime = 0;

            public static void SetPreChecker(Selectable target, Func<bool> pre_checker)
            {
                if (target == null)
                    return;
                var comp = target.GetComponent<UIClickWrapper>();
                if (comp == null)
                {
                    if (pre_checker == null)
                        return;

                    comp = target.gameObject.AddComponent<UIClickWrapper>();
                    comp._SelectableTarget = target;
                }
                comp._PreChecker = pre_checker;
            }

            public static void SetClickCallBack(Selectable target, UnityEngine.Events.UnityAction call_back, bool use_cd)
            {
                SetClickCallBack(target, call_back, use_cd ? DefaultClickCDTime : 0);
            }

            public static void SetClickCallBack(Selectable target, UnityEngine.Events.UnityAction call_back, float cd_time)
            {
                if (target == null)
                    return;
                var comp = target.GetComponent<UIClickWrapper>();
                if (comp == null)
                {
                    if (call_back == null)
                        return;

                    comp = target.gameObject.AddComponent<UIClickWrapper>();
                    comp._SelectableTarget = target;
                }
                comp._ClickCDTime = cd_time;
                comp._Action = call_back;
            }

            void IPointerClickHandler.OnPointerClick(PointerEventData eventData)
            {
                if (eventData.button != PointerEventData.InputButton.Left)
                    return;

                //检查
                if (_PreChecker != null && !_PreChecker())
                    return;

                if (_NextClickTime > Time.timeAsDouble) //CD 检查
                    return;
                if (_Action == null)
                    return;

                if (_SelectableTarget != null && _SelectableTarget.IsActive() && _SelectableTarget.IsInteractable())
                {
                    _NextClickTime = Time.timeAsDouble + _ClickCDTime; //赋值CD
                    _Action();
                }
            }

            void IDynamicComponent.OnDynamicRelease()
            {
                _Action = null;
                _PreChecker = null;
            }
        }
    }
}
