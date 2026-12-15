using System;
using System.Collections.Generic;
using UnityEngine;

/*************************************************************************************
 * Author  : cunyu.fan
 * Time    : 2021/5/25
 * Title   : 
 * Desc    : 
*************************************************************************************/

namespace FH.UI
{
    public sealed class UIViewCompReference : MonoBehaviour
    {
        private static List<UIViewCompReference> _Temp = new List<UIViewCompReference>();

        [System.Serializable]
        public struct Pair
        {
            public string name;
            public UnityEngine.Object obj;
            public Pair(string name, UnityEngine.Object obj)
            {
                this.name = name;
                this.obj = obj;
            }
        }
        //表示本脚本属于父级prefab还是属于自己
        public string _prefab_name;

        public Pair[] _objs = new Pair[0];

        public UnityEngine.Object Get(string key)
        {
            UnityEngine.Object ret = null;
            for (int i = 0; i < _objs.Length; i++)
            {
                if (_objs[i].name == key)
                {
                    ret = _objs[i].obj;
                    break;
                }
            }
            if (!ret)
            {
                Debug.LogErrorFormat(this, "can't find the obj {0}", key);
                return null;
            }
            return ret;
        }

        public UnityEngine.Object Get(int index, string key)
        {
            if (index < 0 || index >= _objs.Length)
            {
                UnityEngine.Debug.LogError($"{index} is not In [0,{_objs.Length})", this);
                return null;
            }

            if (_objs[index].name != key)
            {
                UnityEngine.Debug.LogError($"obj's name at {index} is not {key}", this);
            }

            var ret = _objs[index].obj;
            if (!ret)
                return null;
            return ret;
        }

        public T Get<T>(string key) where T : UnityEngine.Object
        {
            UnityEngine.Object ret = Get(key);
            return ret as T;
        }

        public T Get<T>(int index, string key) where T : UnityEngine.Object
        {
            UnityEngine.Object ret = Get(index, key);
            return ret as T;
        }

        public UnityEngine.GameObject GetGameObject(string key)
        {
            UnityEngine.Object ret = Get(key);
            if (!ret)
                return null;

            if (ret is GameObject obj)
                return obj;
            else if (ret is Component comp)
                return comp.gameObject;
            return null;
        }

        public UnityEngine.GameObject GetGameObject(int index, string key)
        {
            UnityEngine.Object ret = Get(index, key);
            if (!ret)
                return null;

            if (ret is GameObject obj)
                return obj;
            else if (ret is Component comp)
                return comp.gameObject;
            return null;
        }


        public static UIViewCompReference Find(GameObject obj, string prefab_name)
        {
            UIViewCompReference ret = null;
            _Temp.Clear();
            obj.GetComponents<UIViewCompReference>(_Temp);
            for (int i = 0; i < _Temp.Count; i++)
            {
                if (_Temp[i]._prefab_name == prefab_name)
                {
                    ret = _Temp[i];
                    break;
                }
            }
            _Temp.Clear();
            return ret;
        }

#if UNITY_EDITOR
        public int EdIndexOf(string key)
        {
            for (int i = 0; i < _objs.Length; i++)
            {
                if (_objs[i].name == key)
                    return i;
            }
            return -1;
        }

        public void EdClear()
        {
            _objs = new Pair[0];
        }

        public bool EdExist(string key)
        {
            for (int i = 0; i < _objs.Length; i++)
            {
                if (_objs[i].name == key)
                    return true;
            }
            return false;
        }

        public void EdAdd(string key, UnityEngine.Object obj)
        {
            if (!Application.isEditor)
                return;

            List<Pair> t = new List<Pair>(_objs);
            t.Add(new Pair(key, obj));
            _objs = t.ToArray();
        }

        public void EdSet(string key, UnityEngine.Object obj)
        {
            for (int i = 0; i < _objs.Length; i++)
            {
                if (_objs[i].name == key)
                {
                    _objs[i].obj = obj;
                    return;
                }
            }

            Debug.AssertFormat(false, "找不到 {0}", key);
        }
#endif
    }
}
