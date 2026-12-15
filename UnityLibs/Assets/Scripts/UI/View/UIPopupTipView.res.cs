//AutoGen, Don't modify this file

using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;
namespace Game
{

    //PrefabPath:"Assets/Res/UI/Prefab/PopupTip.prefab", ParentPrefabPath:"", CsClassName:"UIPopupTipView", ParentCsClassName:"FH.UI.UIBaseView"
    public partial class UIPopupTipView : FH.UI.UIBaseView
    {
        public  const string CPath = "Assets/Res/UI/Prefab/PopupTip.prefab";

		public UnityEngine.RectTransform _PopupTip;
		public UnityEngine.UI.RawImage _BG;
		public UnityEngine.RectTransform _Content;

        #region AutoGen
        public override string GetPath() { return CPath; }

        protected override void _AutoInit()
        {
            base._AutoInit();
            var refs = _FindViewReference("PopupTip");
            if (refs == null)
                return;

			_PopupTip = refs.Get<UnityEngine.RectTransform>("_PopupTip");
			_BG = refs.Get<UnityEngine.UI.RawImage>("_BG");
			_Content = refs.Get<UnityEngine.RectTransform>("_Content");

        }

        protected override void _AutoDestroy()
        {
            base._AutoDestroy();


        }


        #endregion
    }

}
