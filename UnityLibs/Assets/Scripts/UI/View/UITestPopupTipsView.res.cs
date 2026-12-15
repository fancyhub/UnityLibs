//AutoGen, Don't modify this file

using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;
namespace Game
{

    //PrefabPath:"Assets/Res/UI/Prefab/TestPopupTips.prefab", ParentPrefabPath:"", CsClassName:"UITestPopupTipsView", ParentCsClassName:"FH.UI.UIBaseView"
    public partial class UITestPopupTipsView : FH.UI.UIBaseView
    {
        public  const string CPath = "Assets/Res/UI/Prefab/TestPopupTips.prefab";

		public UnityEngine.RectTransform _TestPopupTips;
		public UIButtonView _BtnClose;
		public UnityEngine.UI.RawImage _Img;
		public UIButtonView _BtnShowTip_0;
		public UIButtonView _BtnShowTip_1;
		public UIButtonView _BtnShowTip_2;
		public UIButtonView _BtnShowTip_3;
		public List<UIButtonView> _BtnShowTip_list = new List<UIButtonView>();

        #region AutoGen
        public override string GetPath() { return CPath; }

        protected override void _AutoInit()
        {
            base._AutoInit();
            var refs = _FindViewReference("TestPopupTips");
            if (refs == null)
                return;

			_TestPopupTips = refs.Get<UnityEngine.RectTransform>("_TestPopupTips");
			_BtnClose = _CreateSub<UIButtonView>(refs.GetGameObject("_BtnClose"));
			_Img = refs.Get<UnityEngine.UI.RawImage>("_Img");
			_BtnShowTip_0 = _CreateSub<UIButtonView>(refs.GetGameObject("_BtnShowTip_0"));
			_BtnShowTip_1 = _CreateSub<UIButtonView>(refs.GetGameObject("_BtnShowTip_1"));
			_BtnShowTip_2 = _CreateSub<UIButtonView>(refs.GetGameObject("_BtnShowTip_2"));
			_BtnShowTip_3 = _CreateSub<UIButtonView>(refs.GetGameObject("_BtnShowTip_3"));
			_BtnShowTip_list.Add(_BtnShowTip_0);
			_BtnShowTip_list.Add(_BtnShowTip_1);
			_BtnShowTip_list.Add(_BtnShowTip_2);
			_BtnShowTip_list.Add(_BtnShowTip_3);

        }

        protected override void _AutoDestroy()
        {
            base._AutoDestroy();

			if( _BtnClose != null ) { _BtnClose.Destroy(); _BtnClose=null;}
			if( _BtnShowTip_0 != null ) { _BtnShowTip_0.Destroy(); _BtnShowTip_0=null;}
			if( _BtnShowTip_1 != null ) { _BtnShowTip_1.Destroy(); _BtnShowTip_1=null;}
			if( _BtnShowTip_2 != null ) { _BtnShowTip_2.Destroy(); _BtnShowTip_2=null;}
			if( _BtnShowTip_3 != null ) { _BtnShowTip_3.Destroy(); _BtnShowTip_3=null;}
			_BtnShowTip_list.Clear();

        }


        #endregion
    }

}
