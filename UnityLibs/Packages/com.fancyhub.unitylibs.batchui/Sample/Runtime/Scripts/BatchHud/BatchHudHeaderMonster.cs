/*************************************************************************************
 * Author  : cunyu.fan
 * Time    : 2026/12/18
 * Title   : 
 * Desc    : 
*************************************************************************************/
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FH.BatchUI.Sample.Batch
{

    [RequireComponent(typeof(RectTransform))]
    public sealed class BatchHudHeaderMonster : MonoBehaviour
    {
        [System.Serializable]
        public struct MonsterHeadData
        {
            public string Name;
            public BatchHudBuffSlot.Data Buff1;
            public BatchHudBuffSlot.Data Buff2;
            public float Time;
            public Vector2 Pos;
        }

        public BatchHudProgressBar HP;
        public BatchText Name;
        public BatchHudBuffSlot BuffSlot1;
        public BatchHudBuffSlot BuffSlot2;

        public MonsterHeadData _Data;
        private float _ElapsedTime;
        private RectTransform _RectTransform;
        private RectTransform _GetRectTran()
        {
            if (_RectTransform == null)
                _RectTransform = GetComponent<RectTransform>();
            return _RectTransform;
        }

        internal SmallPool Pool;



        public void SetData(MonsterHeadData data)
        {
            _Data = data;
            _ElapsedTime = 0;

            Name.text = _Data.Name;
            BuffSlot1.SetData(_Data.Buff1);
            BuffSlot2.SetData(_Data.Buff2);
            _GetRectTran().anchoredPosition = data.Pos;
        }

        public void Update()
        {
            _ElapsedTime += Time.deltaTime;
            if (_ElapsedTime > _Data.Time)
            {
                Pool.Free(gameObject);
                return;
            }

            float progress = _ElapsedTime / _Data.Time;
            HP.SetData(progress);
        }
    }
}
