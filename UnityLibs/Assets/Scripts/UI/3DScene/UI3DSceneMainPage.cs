using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using FH.UI;
using FH;

namespace Game
{

    public class UI3DSceneMainPage : FH.UI.UIPageBase<Game.UI3DSceneMainPanelView>
    {
        protected override void OnUI2Open()
        {
            base.OnUI2Open();
            BaseView._BtnClose.OnClick = () =>
            {
                UIMgr.ChangeScene<UISceneMain>();
            };

            BaseView._BtnGroupDialog.OnClick = () =>
            {
                FH.UI.UIMgr.OpenUI<UITestUIGroupDialogPage>(new FH.UI.PageOpenInfo()
                {
                    GroupChannel = FH.UI.EUIPageGroupChannel.Free,
                    AddToScene = true,
                    GroupUniquePage = false,
                    ParentInfo = FH.UI.EUIViewLayer.Dialog,
                    UITagRule = FH.UI.EUITagRuleType.FullScreenPage,
                });
            };

            BaseView._BatchHud.ExtSetGameObjectActive(true);
            BaseView._NormalHud.ExtSetGameObjectActive(false);

            BaseView._BtnBatchHud.OnClick = () =>
            {
                BaseView._BatchHud.ExtSetGameObjectActive(true);
                BaseView._NormalHud.ExtSetGameObjectActive(false);
            };

            BaseView._BtnNormalHud.OnClick = () =>
            {
                BaseView._BatchHud.ExtSetGameObjectActive(false);
                BaseView._NormalHud.ExtSetGameObjectActive(true);
            };
        }

        protected override void OnUI5Close()
        {
        }
    }
}