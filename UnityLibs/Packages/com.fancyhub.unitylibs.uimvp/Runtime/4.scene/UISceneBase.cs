using System;
using System.Collections.Generic;

namespace FH.UI
{
    public abstract class UISceneBase : UIElement, IUIScene
    {
        public abstract void OnSceneEnter(IUIScene lastScene);
        public virtual void OnSceneExit(IUIScene nextScene)
        {
        }

        public abstract void OnUpdate();

        public T OpenUI<T>(
            EUIPageGroupChannel groupChannel = EUIPageGroupChannel.Free,
            bool groupUniquePage = false,
            bool addToScene = true,
            EUIViewLayer viewLayer = EUIViewLayer.Normal,
            UnityEngine.RectTransform Parent = null,
            EUITagRuleType uiTagRule = EUITagRuleType.None,
            IResHolder resHolder = null) where T : UIPageBase, new()
        {
            PageOpenInfo defaultInfo = PageOpenInfo.Default;
            defaultInfo.GroupChannel = groupChannel;
            defaultInfo.GroupUniquePage = groupUniquePage;
            defaultInfo.AddToScene = addToScene;
            defaultInfo.ParentInfo = UIViewParentInfo.Create(viewLayer, Parent);
            defaultInfo.UITagRule = uiTagRule;
            defaultInfo.ResHolder = resHolder;

            return UIMgr.OpenUI<T>(defaultInfo);
        }
    }
}
