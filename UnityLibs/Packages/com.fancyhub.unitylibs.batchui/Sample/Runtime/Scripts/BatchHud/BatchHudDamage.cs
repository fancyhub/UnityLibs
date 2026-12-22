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

namespace FH.BatchUI.Sample.Batch
{
    [RequireComponent(typeof(RectTransform))]
    public sealed class BatchHudDamage : MonoBehaviour
    {
        public struct Data
        {
            public int Value;
            public float Time;
            public Vector2 AnchorPos;
        }

        public BatchImageText Text;
        public float UpSpeed = 1;

        private Data _Data;
        private float _ElapsedTime;

        private RectTransform _RectTransform;

        internal SmallPool Pool;

        private RectTransform _GetRectTran()
        {
            if (_RectTransform == null)
                _RectTransform = GetComponent<RectTransform>();
            return _RectTransform;
        }

        public void SetData(Data data)
        {
            _Data = data;
            Text.text = data.Value.ToString();
            _ElapsedTime = 0;

            _GetRectTran().anchoredPosition = data.AnchorPos;
        }

        public void Update()
        {
            _ElapsedTime += Time.deltaTime;
            if (_ElapsedTime > _Data.Time)
            {

                Pool.Free(gameObject);
                return;
            }

            var pos = _Data.AnchorPos;
            pos.y += _ElapsedTime * UpSpeed;
            var color = Text.color;
            color.a = 1.0f - _ElapsedTime / _Data.Time;
            Text.color = color;
            _GetRectTran().anchoredPosition = pos;
        }
    }
}
