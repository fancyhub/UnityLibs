using FH.UI;
using System;
using System.Collections.Generic;

namespace Game
{
    public class UITestUIGroupDialogPage : FH.UI.UIPageBase<UITestUIGroupDialogView>
    {
        protected override void OnUI2Open()
        {
            base.OnUI2Open();
            BaseView._BtnClose.OnClick = this.UIClose;
            BaseView._Title.text = $"{GroupPageInfo.GroupChannel}_{TagInfo.TagRuleType}_{UIElementId}";

            BaseView._BtnOpenFree.OnClick = () =>
                {
                    FH.UI.UIMgr.OpenUI<UITestUIGroupDialogPage>(new FH.UI.PageOpenInfo()
                    {
                        GroupChannel = FH.UI.EUIPageGroupChannel.Free,
                        AddToScene = true,
                        GroupUniquePage = false,
                        ParentInfo = FH.UI.EUIViewLayer.Dialog,
                        UITagRule = FH.UI.EUITagRuleType.Dialog,
                    });
                };

            BaseView._BtnOpenFreeUnique.OnClick = () =>
            {
                FH.UI.UIMgr.OpenUI<UITestUIGroupDialogPage>(new FH.UI.PageOpenInfo()
                {
                    GroupChannel = FH.UI.EUIPageGroupChannel.Free,
                    AddToScene = true,
                    GroupUniquePage = true,
                    ParentInfo = FH.UI.EUIViewLayer.Dialog,
                    UITagRule = FH.UI.EUITagRuleType.Dialog,
                });
            };

            BaseView._BtnOpenStack.OnClick = () =>
            {
                FH.UI.UIMgr.OpenUI<UITestUIGroupDialogPage>(new FH.UI.PageOpenInfo()
                {
                    GroupChannel = FH.UI.EUIPageGroupChannel.Stack,
                    AddToScene = true,
                    GroupUniquePage = false,
                    ParentInfo = FH.UI.EUIViewLayer.Dialog,

                    UITagRule = FH.UI.EUITagRuleType.FullScreenPage,
                });
            };

            BaseView._BtnOpenStackUnique.OnClick = () =>
            {
                FH.UI.UIMgr.OpenUI<UITestUIGroupDialogPage>(new FH.UI.PageOpenInfo()
                {
                    GroupChannel = FH.UI.EUIPageGroupChannel.Stack,
                    AddToScene = true,
                    GroupUniquePage = true,
                    ParentInfo = FH.UI.EUIViewLayer.Dialog,

                    UITagRule = FH.UI.EUITagRuleType.FullScreenPage,
                });
            };

            BaseView._BtnOpenQueue.OnClick = () =>
            {
                FH.UI.UIMgr.OpenUI<UITestUIGroupDialogPage>(new FH.UI.PageOpenInfo()
                {
                    GroupChannel = FH.UI.EUIPageGroupChannel.Queue,
                    AddToScene = true,
                    GroupUniquePage = false,
                    ParentInfo = FH.UI.EUIViewLayer.Dialog,
                    UITagRule = FH.UI.EUITagRuleType.FullScreenPage,
                });
            };

            BaseView._BtnOpenQueueUnique.OnClick = () =>
            {
                FH.UI.UIMgr.OpenUI<UITestUIGroupDialogPage>(new FH.UI.PageOpenInfo()
                {
                    GroupChannel = FH.UI.EUIPageGroupChannel.Queue,
                    AddToScene = true,
                    GroupUniquePage = true,
                    ParentInfo = FH.UI.EUIViewLayer.Dialog,
                    UITagRule = FH.UI.EUITagRuleType.FullScreenPage,
                });
            };
        }

        protected override void OnUI5Close()
        {
        }
    }
}
