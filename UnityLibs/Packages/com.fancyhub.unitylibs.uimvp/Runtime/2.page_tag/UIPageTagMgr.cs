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
    
    /// <summary>
    /// Tag 的矩阵,  
    /// </summary>
    public sealed class UIPageTagMgr : IUIPageTagMgr
    {
        private Dictionary<EUITagRuleType, UITagRuleItem> _Dict = new();
        private UITagMatrix _TagMatrix = new UITagMatrix();
        public UIPageTagMgr(List<UITagRuleItem> configs)
        {
            foreach (var p in configs)
            {
                if (p.RuleType == EUITagRuleType.None)
                    continue;
                if (p.IsEmpty())
                    continue;
                if (!p.CheckValid())
                    continue;

                _Dict.Add(p.RuleType, p);
            }
        }

        public void Register(IUITagPage target, EUITagRuleType tagRuleId)        
        {
            if (target == null)
                return;            
            if (tagRuleId == EUITagRuleType.None)
                return;

            if (!_Dict.TryGetValue(tagRuleId, out var item))
                return;

            if (item.SelfTags == BitEnum64<EUITag>.Zero)
                return;

            if (_TagMatrix.Register(target, item.SelfTags.Value))
            {
                UILog._.D("Page:{0}, add tag to page succ", target.UIElementId);
            }
            else
            {
                UILog._.D("Page:{0}, add tag to page failed, tag {1} is not supported", target.UIElementId, item.SelfTags.Value);
            }
        }

        public void Unregister(int page_id)
        {
            if (_TagMatrix.Unregister(page_id))
            {
                UILog._.D("Page:{0}, remove page tag succ", page_id);
            }
        }


        public void ApplyMask(int mask_id, EUITagRuleType tagRuleId)
        {
            if (tagRuleId == EUITagRuleType.None)
                return;

            if (!_Dict.TryGetValue(tagRuleId, out var item))
                return;

            if (item.HideMask.Value == 0)
                return;

            if (_TagMatrix.ApplyHideMask(mask_id, item.HideMask.Value))
            {
                UILog._.D("Page:{0}, add mask to page succ", mask_id);
            }
            else
            {
                UILog._.D("Page:{0}, add mask to page succ, failed", mask_id);
            }

        }

        public void WithdrawMask(int mask_id)
        {
            if (_TagMatrix.RemoveHideMask(mask_id))
            {
                UILog._.D("Page:{0}, remove page mask succ", mask_id);
            }
        }
    }
}
