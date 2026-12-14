/*************************************************************************************
 * Author  : cunyu.fan
 * Time    : 2021/6/1 
 * Title   : 
 * Desc    : 
*************************************************************************************/

using System;
using System.Collections.Generic;
using UnityEngine;

namespace FH.UI
{
    public static class UIElementID
    {
        private static int _id_gen = 1;
        public static int Next => _id_gen++;
    }

    public interface IUIElement : IDestroyable, ICPtr
    {
        int UIElementId { get; }
        bool IsDestroyed();
    }

    /// <summary>
    /// UI Presenter
    /// </summary>
    public interface IUIPage : IUIElement
    {
        public void UIOpen();
        public void UIShow();
        public void UIHide();
        public void UIClose();
    }

    /// <summary>
    /// UI View
    /// </summary>
    public interface IUIView : IUIElement
    {
        void SetOrder(int order, bool relative = false);
    }

    public interface IUISelectable
    {
        bool Selected { get; set; }
        void SetBtnClickCb(Action<IUISelectable, long> cb);
    }


    #region Res Page
    public interface IUIResPage : IHolderCallBack, IUIElement
    {
        internal void SetResHolder(IResHolder resHolder);
        public IResHolder ResHolder { get; }
    }
    #endregion

    #region PageGroup
    public enum EUIPageGroupType
    {
        Free,
        Stack,
        Queue,
    }

    public struct UIGroupPageInfo
    {
        public readonly IUIPageGroupMgr Mgr;
        public readonly EUIPageGroupChannel GroupChannel;

        public UIGroupPageInfo(IUIPageGroupMgr mgr, EUIPageGroupChannel channel)
        {
            this.Mgr = mgr;
            this.GroupChannel = channel;
        }

        public UIGroupPageInfo(IUIPageGroupMgr mgr)
        {
            this.Mgr = mgr;
            this.GroupChannel = default;
        }
    }

    public interface IUIGroupPage : IUIElement
    {
        public void SetPageGroupVisible(bool visible);
    }

    //internal interface IUIGroupPage : IUIGroupCallback
    //{
    //    public UIGroupPageInfo GroupPageInfo { get; }
    //    internal void SetGroupPageInfo(IUIPageGroupMgr mgr, EUIPageGroupChannel channel);        
    //}

    /// <summary>
    /// 这里只是管理 Page, 调用的方法就是 Show 和 Hide
    /// </summary>
    public interface IUIPageGroup
    {
        /// <summary>
        /// clear 空的UIPage
        /// </summary>
        public void ClearEmpty();
        public bool AddPage(IUIGroupPage page);
        public bool RemovePage(int pageId);
        public T ShowPage<T>() where T : class, IUIGroupPage;

        public EUIPageGroupType GroupType { get; }
        public EUIPageGroupChannel Channel { get; }
    }

    /// <summary>
    /// PageGroup 的管理类
    /// </summary>
    public interface IUIPageGroupMgr
    {
        public bool AddPage(IUIGroupPage page, EUIPageGroupChannel channel);

        public bool RemovePage(int pageId);

        public T ShowPage<T>(EUIPageGroupChannel channel) where T : class, IUIGroupPage;

        public IUIPageGroup GetGroup(EUIPageGroupChannel channel);
    }
    #endregion

    #region Page Tag
    public struct UITagInfo
    {
        internal readonly IUIPageTagMgr Mgr;
        public readonly EUITagRuleType TagRuleType;
        internal UITagInfo(IUIPageTagMgr mgr, EUITagRuleType tagRuleType)
        {
            Mgr = mgr;
            TagRuleType = tagRuleType;
        }
    }

    public interface IUITagPage : IUIElement
    {
        void SetTagVisible(bool visible);
    }    
     
    public interface IUIPageTagMgr
    {
        public void Register(IUITagPage page, EUITagRuleType tagRuleId);
        public void Unregister(int page_id);

        public void ApplyMask(int mask_id, EUITagRuleType tagRuleId);
        public void WithdrawMask(int mask_id);
    }
    #endregion

    #region LayerView

    public struct UIViewParentInfo
    {
        public readonly EUIViewLayer Layer;
        public readonly RectTransform Parent;

        public UIViewParentInfo(EUIViewLayer layer, RectTransform parent)
        {
            Layer = layer;
            Parent = parent;
        }

        public static implicit operator UIViewParentInfo(EUIViewLayer v)
        {
            return new UIViewParentInfo(v, null);
        }

        public static implicit operator UIViewParentInfo(RectTransform tran)
        {
            return new UIViewParentInfo(default, tran);
        }

        public static UIViewParentInfo Create(EUIViewLayer layer, RectTransform parent = null)
        {
            return new UIViewParentInfo(layer, parent);
        }

        public static UIViewParentInfo Create(RectTransform parent)
        {
            return new UIViewParentInfo(default, parent);
        }
    }

    public struct UILayerViewInfo
    {
        internal readonly IUILayerViewMgr Mgr;
        public UIViewParentInfo info;

        internal UILayerViewInfo(IUILayerViewMgr mgr, UIViewParentInfo info)
        {
            Mgr = mgr;
            this.info = info;            
        }

        public RectTransform GetParent()
        {
            if (info.Parent != null)
                return info.Parent;
            if (Mgr == null)
                return null;
            return Mgr.GetLayer(info.Layer);
        }
    }

    public interface IUILayerViewPage : IUIElement
    {        
    }

    public interface IUILayerViewMgr
    {
        public UnityEngine.RectTransform GetLayer(EUIViewLayer layer);
    }

    #endregion


    #region IUIScene


    public interface IUIScene : IUIElement
    {
        public void OnSceneEnter(IUIScene lastScene);
        public void OnSceneExit(IUIScene nextScene);
        public void OnUpdate();
    }

    public struct UIScenePageInfo
    {
        public readonly IUISceneMgr Mgr;
        public readonly bool AddToScene;
        internal UIScenePageInfo(IUISceneMgr mgr, bool add_to_scene)
        {
            Mgr = mgr;
            AddToScene = add_to_scene;
        }
    }

    public interface IUIScenePage : IUIElement
    {
    }

    public interface IUISceneMgr
    {
        public void AddPage(IUIScenePage page);
    }
    #endregion
}
