//AutoGen, Don't modify this file

using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;
namespace Game
{

    //PrefabPath:"Assets/Res/UI/Prefab/PopupTiIptem.prefab", ParentPrefabPath:"", CsClassName:"UIPopupTiIptemView", ParentCsClassName:"FH.UI.UIBaseView"
    public partial class UIPopupTiIptemView : FH.UI.UIBaseView
    {
        public  const string CPath = "Assets/Res/UI/Prefab/PopupTiIptem.prefab";

		public UnityEngine.UI.Image _PopupTiIptem;
		public UnityEngine.UI.Text _Text;

        #region AutoGen
        public override string GetPath() { return CPath; }

        protected override void _AutoInit()
        {
            base._AutoInit();
            var refs = _FindViewReference("PopupTiIptem");
            if (refs == null)
                return;

			_PopupTiIptem = refs.Get<UnityEngine.UI.Image>("_PopupTiIptem");
			_Text = refs.Get<UnityEngine.UI.Text>("_Text");

        }

        protected override void _AutoDestroy()
        {
            base._AutoDestroy();


        }


        #endregion
    }

}
