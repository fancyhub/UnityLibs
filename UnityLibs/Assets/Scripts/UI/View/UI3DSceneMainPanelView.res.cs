//AutoGen, Don't modify this file

using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;
namespace Game
{

    //PrefabPath:"Assets/Res/UI/Prefab/3DSceneMainPanel.prefab", ParentPrefabPath:"", CsClassName:"UI3DSceneMainPanelView", ParentCsClassName:"FH.UI.UIBaseView"
    public partial class UI3DSceneMainPanelView : FH.UI.UIBaseView
    {
        public  const string CPath = "Assets/Res/UI/Prefab/3DSceneMainPanel.prefab";

		public UnityEngine.RectTransform _3DSceneMainPanel;
		public UnityEngine.RectTransform _BatchHud;
		public UnityEngine.RectTransform _NormalHud;
		public UIButtonView _BtnClose;
		public UIButtonView _BtnNormalHud;
		public UIButtonView _BtnBatchHud;
		public UIButtonView _BtnGroupDialog;

        #region AutoGen
        public override string GetPath() { return CPath; }

        protected override void _AutoInit()
        {
            base._AutoInit();
            var refs = _FindViewReference("3DSceneMainPanel");
            if (refs == null)
                return;

			_3DSceneMainPanel = refs.Get<UnityEngine.RectTransform>("_3DSceneMainPanel");
			_BatchHud = refs.Get<UnityEngine.RectTransform>("_BatchHud");
			_NormalHud = refs.Get<UnityEngine.RectTransform>("_NormalHud");
			_BtnClose = _CreateSub<UIButtonView>(refs.GetGameObject("_BtnClose"));
			_BtnNormalHud = _CreateSub<UIButtonView>(refs.GetGameObject("_BtnNormalHud"));
			_BtnBatchHud = _CreateSub<UIButtonView>(refs.GetGameObject("_BtnBatchHud"));
			_BtnGroupDialog = _CreateSub<UIButtonView>(refs.GetGameObject("_BtnGroupDialog"));

        }

        protected override void _AutoDestroy()
        {
            base._AutoDestroy();

			if( _BtnClose != null ) { _BtnClose.Destroy(); _BtnClose=null;}
			if( _BtnNormalHud != null ) { _BtnNormalHud.Destroy(); _BtnNormalHud=null;}
			if( _BtnBatchHud != null ) { _BtnBatchHud.Destroy(); _BtnBatchHud=null;}
			if( _BtnGroupDialog != null ) { _BtnGroupDialog.Destroy(); _BtnGroupDialog=null;}

        }


        #endregion
    }

}
