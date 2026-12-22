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
    public sealed class BatchHudDemo : MonoBehaviour
    {
        public RectTransform InactiveDummy;

        [Space(10)]
        public RectTransform HeadUIRoot;
        public BatchHudHeaderMonster HeaderMonsterPrefab;

        [Space(10)]
        public RectTransform DamgeRoot;
        public BatchHudDamage DamagePrefab;

        [Space(10)]
        public BatchHudSkillButton SkillButton1;
        public BatchHudSkillButton SkillButton2;
        [Space(10)]
        public List<Sprite> BuffIcons = new List<Sprite>();

        private RectTransform _RectTransform;
        private RectTransform _GetRectTran()
        {
            if (_RectTransform == null)
                _RectTransform = GetComponent<RectTransform>();
            return _RectTransform;
        }

        private Sprite _RandomBuffIcon()
        {
            if (BuffIcons.Count == 0)
                return null;

            int index = UnityEngine.Random.Range(0, BuffIcons.Count);
            return BuffIcons[index];
        }

        public void Start()
        {
            SkillButton1.Pressed += OnSkillPressed;
            SkillButton2.Pressed += OnSkillPressed2;
        }

        private void OnSkillPressed(BatchHudSkillButton obj)
        {
            for (int i = 0; i < 50; i++)
            {
                CreateDamage();
            }
        }

        private void OnSkillPressed2(BatchHudSkillButton obj)
        {
            for (int i = 0; i < 20; i++)
            {
                CreateHeaderMosnter();
            }
        }


        private SmallPool _FreePoolDamage;
        private void CreateDamage()
        {
            if (_FreePoolDamage == null)
                _FreePoolDamage = new SmallPool(DamagePrefab.gameObject, DamgeRoot, InactiveDummy);

            BatchHudDamage target = _FreePoolDamage.Create<BatchHudDamage>();
            target.Pool = _FreePoolDamage;

            var value = UnityEngine.Random.Range(1, 20);
            target.SetData(new BatchHudDamage.Data()
            {
                Value = -value,
                Time = 3,
                AnchorPos = RandomScreenPos(-0.4f, 0.4f),
            });
        }


        private SmallPool _FreePoolMonsterHeader;
        private void CreateHeaderMosnter()
        {
            if (_FreePoolMonsterHeader == null)
                _FreePoolMonsterHeader = new SmallPool(HeaderMonsterPrefab.gameObject, HeadUIRoot, InactiveDummy);

            BatchHudHeaderMonster target = _FreePoolMonsterHeader.Create<BatchHudHeaderMonster>();
            target.Pool = _FreePoolMonsterHeader;

            BatchHudHeaderMonster.MonsterHeadData data = new BatchHudHeaderMonster.MonsterHeadData();
            {
                data.Time = UnityEngine.Random.Range(4, 10);
                data.Name = "你好,Hello";
                data.Pos = RandomScreenPos(-0.2f, 0.2f);

                var icon1 = _RandomBuffIcon();
                var icon2 = _RandomBuffIcon();
                if (icon1 == null)
                {
                    icon1 = icon2;
                    icon2 = null;
                }

                if (icon1 == icon2)
                    icon2 = null;

                if (icon1 != null)
                {
                    data.Buff1 = new BatchHudBuffSlot.Data()
                    {
                        Time = UnityEngine.Random.Range(2, data.Time),
                        Icon = icon1,
                    };
                }

                if (icon2 != null)
                {
                    data.Buff2 = new BatchHudBuffSlot.Data()
                    {
                        Time = UnityEngine.Random.Range(2, data.Time),
                        Icon = icon2,
                    };
                }
            }
            target.SetData(data);
        }

        private Vector2 RandomScreenPos(float min, float max)
        {
            var size = _GetRectTran().rect.size;
            float x = UnityEngine.Random.Range(min, max) * size.x;
            float y = UnityEngine.Random.Range(min, max) * size.y;

            return new Vector2(x, y);
        }
    }
}

namespace FH.BatchUI.Sample
{
    internal class SmallPool
    {
        private GameObject _Prefab;
        private RectTransform _InactiveDummy;
        private RectTransform _ActiveDummy;
        private Queue<GameObject> _FreeList = new Queue<GameObject>();
        public SmallPool(GameObject prefab, RectTransform activeDummy, RectTransform inactiveDummy)
        {
            this._Prefab = prefab;
            this._ActiveDummy = activeDummy;
            this._InactiveDummy = inactiveDummy;
        }

        public GameObject Create()
        {
            if (_FreeList.Count > 0)
            {
                var ret = _FreeList.Dequeue();
                ret.transform.SetParent(_ActiveDummy.transform, false);
                return ret;
            }
            else
            {
                GameObject ret = GameObject.Instantiate(_Prefab);
                ret.transform.SetParent(_ActiveDummy, false);
                return ret;
            }
        }

        public T Create<T>() where T : MonoBehaviour
        {
            var ret = Create();
            return ret.GetComponent<T>();
        }

        public void Free(GameObject obj)
        {
            obj.transform.SetParent(_InactiveDummy, false);
            _FreeList.Enqueue(obj);
        }
    }
}