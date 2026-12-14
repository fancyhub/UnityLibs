/*************************************************************************************
 * Author  : cunyu.fan
 * Time    : 2024/6/2
 * Title   : 
 * Desc    : 
*************************************************************************************/

using System;
using System.Collections.Generic;
using UnityEngine;


namespace FH.UI
{
    public class UITagEmptyPage : UIElement, IUITagPage
    {
        private Action<bool> _VisibleCallback;
        public UITagEmptyPage(Action<bool> VisibleCallBack)
        {
            _VisibleCallback = VisibleCallBack;
        }

        public virtual void SetTagVisible(bool visible)
        {
            _VisibleCallback?.Invoke(visible);
        }
    }
}
