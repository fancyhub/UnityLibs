/*************************************************************************************
 * Author  : cunyu.fan
 * Time    : 2026/12/18
 * Title   : 
 * Desc    : 
*************************************************************************************/
using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FH.BatchUI.Sample.Normal
{
    [RequireComponent(typeof(RectTransform))]
    public sealed class NormalHudBuffSlot : MonoBehaviour
    {
        public Image Icon;
        public Image CoolDown;
        public Image Mask;
        public Text Text;
        public RectTransform Tips;

        [System.Serializable]
        public struct Data
        {
            public Sprite Icon;

            public float Time;
        }

        private Data _Data;
        private float _ElapsedTime;


        public void SetData(Data data)
        {
            _Data = data;

            if (data.Icon == null)
            {
                gameObject.SetActive(false);
                return;
            }
            else
            {
                gameObject.SetActive(true);
                Icon.sprite = _Data.Icon;
            }
        }

        public void Update()
        {
            _ElapsedTime += Time.deltaTime;
            if (_ElapsedTime >= _Data.Time)
            {
                Tips.gameObject.SetActive(false);
                CoolDown.fillAmount = 1.0f;
                Mask.fillAmount = 1.0f;
                return;
            }
            else
            {
                float progress = _ElapsedTime / _Data.Time;
                CoolDown.fillAmount = progress;
                Mask.fillAmount = progress;

                Tips.gameObject.SetActive(true);
                float v = progress * _Data.Time;
                Text.text = Mathf.Ceil(v).ToString() + "s";
            }
        }
    }
}
