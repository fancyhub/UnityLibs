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
    public sealed class UITagMatrix
    {
        private const int MaxChangeCountPerFrame = 1; //一帧只能变一次

        public enum EUpdateResult
        {
            Invalid, //对象无效了, 要删除
            Same,// 没有变化
            Dirty,// 数据脏了, 要写回
            ReachMaxTime, //触发了变化最大次数
        }

        private struct InnerItem
        {
            public int UIElementId;
            public ulong SelfTags;
            public CPtr<IUITagPage> Target;

            public bool Visible;
            public int LastChangedFrameIndex; //什么时候变化的
            public int ChangeCount; //一帧内 visible的变化数量

            public EUpdateResult Update(ulong hide_mask)
            {
                var target = Target.Val;
                if (target == null)
                    return EUpdateResult.Invalid;

                bool new_visible = (hide_mask & SelfTags) == 0;
                if (new_visible == Visible)
                    return EUpdateResult.Same;

                if (LastChangedFrameIndex != Time.frameCount)
                {
                    LastChangedFrameIndex = Time.frameCount;
                    ChangeCount = 0;
                }

                if (ChangeCount > MaxChangeCountPerFrame)
                {
                    UILog._.E("target's tagVisible changed to much in one frame, {0}:{1}", target, ChangeCount);
                    return EUpdateResult.ReachMaxTime;
                }

                Visible = new_visible;
                ChangeCount++;
                return EUpdateResult.Dirty;
            }
        }

        private MyDict<int, InnerItem> _targets_dict; //所有注册的目标对象
        private Dictionary<int, ulong> _hide_mask_dict; //当前的所有apply的 hide mask dict, 是按照 mask_id (UIPage.Id) 来记录的, 方便后续移除
        private ulong _current_hide_mask = 0; //当前的

        public UITagMatrix()
        {
            _targets_dict = new MyDict<int, InnerItem>();
            _hide_mask_dict = new Dictionary<int, ulong>();
        }

        public void ClearTags()
        {
            _current_hide_mask = 0;
            _targets_dict.Clear();
            _hide_mask_dict.Clear();
        }

        public bool Register(IUITagPage target, ulong selfTags)
        {
            if (target == null)
            {
                UILog._.Assert(false, "handler 不能为空");
                return false;
            }

            if (selfTags == 0)
            {
                //UILog._.Assert(false, "tag {0} 要在 [0,{1})", selfTags, C_TAG_MAX);
                return false;
            }

            if (_targets_dict.ContainsKey(target.UIElementId))
            {
                UILog._.Assert(false, "id {0} 对应的tag {1} 重复添加", target.UIElementId, selfTags);
                return false;
            }

            var item = new InnerItem()
            {
                UIElementId = target.UIElementId,
                SelfTags = selfTags,
                Target = new CPtr<IUITagPage>(target),
                Visible = (_current_hide_mask & selfTags) == 0,

                LastChangedFrameIndex = Time.frameCount,
                ChangeCount = 0,
            };

            _targets_dict.Add(target.UIElementId, item);
            target.SetTagVisible(item.Visible);
            return true;
        }

        public bool Unregister(int target_id)
        {
            return _targets_dict.Remove(target_id);
        }

        /// <summary>
        /// hide_mask  page.SetPageTagVisible(!hide_mask[page_tag])
        /// </summary>        
        public bool ApplyHideMask(int mask_id, ulong hide_mask)
        {
            //1. 检查是否存在
            if (_hide_mask_dict.ContainsKey(mask_id))
                return false;

            //2. 添加到dict里面
            _hide_mask_dict.Add(mask_id, hide_mask);

            //3. 计算新的mask
            ulong new_mask = _current_hide_mask | hide_mask;
            if (new_mask == _current_hide_mask) // new >= old
                return true;

            //4. 计算增加的位
            _current_hide_mask = new_mask;

            //5. 遍历 handler            
            _RefreshTargetStatus();

            return true;
        }       

        public bool RemoveHideMask(int target_id)
        {
            //1. 先移除
            if (!_hide_mask_dict.Remove(target_id))
                return false;

            //2. 计算新的mask
            ulong new_mask = 0;
            foreach (var p in _hide_mask_dict)
                new_mask |= p.Value;

            //3. 判断是否一样
            if (new_mask == _current_hide_mask) // new <= old
                return true;

            _current_hide_mask = new_mask;

            //5. 遍历 handler
            _RefreshTargetStatus();
            return true;
        }

        private void _RefreshTargetStatus()
        {
            foreach (var p in _targets_dict)
            {
                var target = p.Value;
                switch (target.Update(_current_hide_mask))
                {
                    case EUpdateResult.Invalid:
                        _targets_dict.Remove(p.Key);
                        break;

                    case EUpdateResult.Same:
                        //Do nothing
                        break;

                    case EUpdateResult.Dirty:
                        _targets_dict[p.Key] = target;
                        target.Target.Val.SetTagVisible(target.Visible); //修改完之后, 再更新
                        break;

                    case EUpdateResult.ReachMaxTime:
                        break;
                }
            }
        }
    }
}
