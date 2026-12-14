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
    //对应的是配置
    public enum EUITagRuleType
    {
        None,        
        ThreeDScene, //3D场景
        Main,//主界面        
        FullScreenPage, //全屏界面
        Dialog, //普通对话框
    }

    [System.Serializable]
    public struct UITagRuleItem
    {
        public EUITagRuleType RuleType; 

        public BitEnum64<EUITag> SelfTags;
        public BitEnum64<EUITag> HideMask;

        public UITagRuleItem(EUITagRuleType ruleType, EUITag tag, BitEnum64<EUITag> hideMask)
        {
            this.RuleType = ruleType;
            SelfTags = BitEnum64<EUITag>.Zero;
            SelfTags[tag] = true;
            HideMask = hideMask;
        }

        public UITagRuleItem(EUITagRuleType ruleType, BitEnum64<EUITag> selfTags, BitEnum64<EUITag> hideMask)
        {
            this.RuleType = ruleType;
            SelfTags = selfTags;
            HideMask = new BitEnum64<EUITag>(0UL);
        }

        public bool CheckValid()
        {
            if ((SelfTags & HideMask) != BitEnum64<EUITag>.Zero)
            {
                UILog._.E("Tag Item:{0}, hideMask cannot hide self", RuleType);
                return false;
            }
            return true;
        }

        public bool IsEmpty()
        {
            return SelfTags == BitEnum64<EUITag>.Zero && HideMask == BitEnum64<EUITag>.Zero;
        }
    }


    /// <summary>
    /// Tag 的矩阵,
    /// </summary>
    [CreateAssetMenu(fileName = "UITagConfig", menuName = "fancyhub/UITagConfig")]
    public class UITagConfig : ScriptableObject
    {
        public List<UITagRuleItem> Data = new List<UITagRuleItem>();
    }
}
