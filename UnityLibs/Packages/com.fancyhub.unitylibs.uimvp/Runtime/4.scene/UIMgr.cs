using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace FH.UI
{
    public struct PageOpenInfo
    {
        public static PageOpenInfo Default = new PageOpenInfo()
        {
            GroupChannel = EUIPageGroupChannel.Free,
            GroupUniquePage = false,

            AddToScene = true,
            ParentInfo = default,

            UITagRule = EUITagRuleType.None,

            ResHolder = null,
        };


        public EUIPageGroupChannel GroupChannel;
        public bool GroupUniquePage;

        public bool AddToScene;

        public UIViewParentInfo ParentInfo;

        public EUITagRuleType UITagRule;

        public IResHolder ResHolder;

        public System.Object UserData;
    }

    public abstract class UIMgr : IUISceneMgr
    {
        private static UIMgr _;
        public static UIMgr Inst
        {
            get
            {
                return _;
            }
        }

        protected CPtr<IUIScene> _CurrentScene;
        private PtrList _CurrentScenePages;
        protected CPtr<IUIScene> _NextScene;

        private UIUpdateList _UpdateList;


        protected IUILayerViewMgr _ViewLayerMgr;
        protected IUIPageTagMgr _TagMgr;
        protected IUIPageGroupMgr _GroupMgr;

        public UIMgr()
        {
            _ = this;
            SceneMgrUpdater.CreateUpdater(_Update);
            _UpdateList = new UIUpdateList();
            FH.UI.UIObjFinder.Show();
        }

        public virtual UIMgr Init()
        {
            _ViewLayerMgr = CreateLayerViewMgr();
            _TagMgr = CreateTagMgr();
            _GroupMgr = CreatePageGroupMgr();
            return this;
        }


        protected virtual IUILayerViewMgr CreateLayerViewMgr()
        {
            var viewLayerMgr = new UILayerViewMgr(UIRoot.Root2D);
            viewLayerMgr.AddLayer(EUIViewLayer.Normal);
            viewLayerMgr.AddLayer(EUIViewLayer.Dialog);
            viewLayerMgr.AddLayer(EUIViewLayer.Top);
            return viewLayerMgr;
        }

        protected virtual IUIPageTagMgr CreateTagMgr()
        {
            List<UITagRuleItem> tagItems = new List<UITagRuleItem>()
                {
                    new UITagRuleItem(EUITagRuleType.Scene,             EUITag.Scene,           BitEnum64<EUITag>.Zero),
                    new UITagRuleItem(EUITagRuleType.MainPage,          EUITag.MainPage,        BitEnum64<EUITag>.Zero),
                    new UITagRuleItem(EUITagRuleType.FullScreenPage,    EUITag.FullScreen,      new BitEnum64<EUITag>(EUITag.Scene,EUITag.MainPage)),
                    new UITagRuleItem(EUITagRuleType.Dialog,            EUITag.Dialog,          BitEnum64<EUITag>.Zero),
                };
            return new UIPageTagMgr(tagItems);
        }

        protected virtual IUIPageGroupMgr CreatePageGroupMgr()
        {
            return new UIPageGroupMgr();
        }

        public void AddPage(IUIScenePage page)
        {
            _CurrentScenePages += page;
        }

        public static IUIPageTagMgr TagMgr
        {
            get
            {
                if (_ == null)
                    return null;
                return _._TagMgr;
            }
        }

        public static IUIScene CurrentScene
        {
            get
            {
                if (_ == null)
                    return null;
                return Inst._CurrentScene.Val;
            }
        }

        public static T OpenUI<T>(PageOpenInfo pageOpenInfo) where T : UIPageBase, new()
        {
            if (_ == null)
                return null;


            T ret = null;
            if (pageOpenInfo.GroupUniquePage)
            {
                ret = _._GroupMgr.ShowPage<T>(pageOpenInfo.GroupChannel);
            }

            if (ret == null)
            {
                ret = new T();
                ret.SetGroupPageInfo(_._GroupMgr, pageOpenInfo.GroupChannel);
                ret.SetTagInfo(_._TagMgr, pageOpenInfo.UITagRule);
                ret.SetUIScenePageInfo(_, pageOpenInfo.AddToScene);
                ret.SetLayerViewInfo(_._ViewLayerMgr, pageOpenInfo.ParentInfo);
                ret.SetResHolder(pageOpenInfo.ResHolder);
                ret.UIOpen();
            }

            return ret;
        }

        public static T OpenUI<T>(
               EUIPageGroupChannel groupChannel = EUIPageGroupChannel.Free,
               bool groupUniquePage = false,
               bool addToScene = true,
               EUIViewLayer viewLayer = EUIViewLayer.Normal,
               UnityEngine.RectTransform parent = null,
               EUITagRuleType uiTagRule = EUITagRuleType.None,
               IResHolder resHolder = null,
               System.Object userData = null) where T : UIPageBase, new()
        {
            PageOpenInfo defaultInfo = PageOpenInfo.Default;
            defaultInfo.GroupChannel = groupChannel;
            defaultInfo.GroupUniquePage = groupUniquePage;
            defaultInfo.AddToScene = addToScene;
            defaultInfo.ParentInfo = UIViewParentInfo.Create(viewLayer, parent);
            defaultInfo.UITagRule = uiTagRule;
            defaultInfo.ResHolder = resHolder;
            defaultInfo.UserData = userData;    
            return OpenUI<T>(defaultInfo);
        }

        public static void ChangeScene<T>() where T : class, IUIScene, new()
        {
            if (_ == null)
                return;

            _._NextScene.Destroy();
            _._NextScene = new CPtr<IUIScene>(_.CreateScene<T>());
        }

        public static UIUpdateList UpdateList
        {
            get
            {
                if (_ == null)
                    return null;

                return _._UpdateList;
            }
            set
            {
            }
        }

        protected virtual IUIScene CreateScene<T>() where T : class, IUIScene, new()
        {
            return new T();
        }


        private void _Update()
        {
            _SwitchScene();
            _CurrentScene.Val?.OnUpdate();
            _UpdateList.Update(UnityEngine.Time.deltaTime);
        }

        private void _SwitchScene()
        {
            IUIScene nextScene = _NextScene.Val;
            if (nextScene == null)
                return;

            IUIScene currentScene = _CurrentScene.Val;
            _CurrentScene = new CPtr<IUIScene>(nextScene);
            _NextScene = null;

            //退出旧的
            currentScene?.OnSceneExit(nextScene);
            _CurrentScenePages?.Destroy();
            _CurrentScenePages = null;

            //进入新的
            nextScene.OnSceneEnter(currentScene);

            currentScene?.Destroy();
        }

        private class SceneMgrUpdater : UnityEngine.MonoBehaviour
        {
            private Action _ActionUpdate;
            public static void CreateUpdater(Action action)
            {
                if (!UnityEngine.Application.isPlaying || action == null)
                    return;

                UnityEngine.GameObject obj = new UnityEngine.GameObject("SceneMgrUpdater");
                SceneMgrUpdater updater = obj.AddComponent<SceneMgrUpdater>();
                updater._ActionUpdate = action;
                UnityEngine.GameObject.DontDestroyOnLoad(obj);
                obj.hideFlags = UnityEngine.HideFlags.HideAndDontSave;
            }

            public void Update()
            {
                _ActionUpdate();
            }
        }
    }
}
