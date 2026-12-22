/*************************************************************************************
 * Author  : cunyu.fan
 * Time    : 2020/5/30
 * Title   : 
 * Desc    : 
*************************************************************************************/

using UnityEngine;

namespace FH
{
    //GameObject pool 相关的操作
    internal static class GameObjectPoolUtil
    {
        internal static GameObject InstNew(string path, GameObject prefab)
        {
            //1. check
            if (null == prefab || string.IsNullOrEmpty(path))
            {
                Log.Assert(null != prefab, "prefab 为空");
                Log.Assert(!string.IsNullOrEmpty(path), "路径为空");
                return null;
            }

            return GoPoolUtil.InstNew(prefab, true);
        }

        internal static AsyncInstantiateOperation<GameObject> InstNewAsync(string path, GameObject prefab)
        {
            //1. check
            if (null == prefab || string.IsNullOrEmpty(path))
            {
                Log.Assert(null != prefab, "prefab 为空");
                Log.Assert(!string.IsNullOrEmpty(path), "路径为空");
                return null;
            }

            return GoPoolUtil.InstNewAsync(prefab, true);
        }

        internal static void InstRename(GameObject obj_inst, GameObject prefab)
        {
#if DEBUG
            if (obj_inst == null || prefab == null)
                return;

            obj_inst.name = prefab.name + "_" + obj_inst.GetInstanceID();
#endif
        }

        internal static void Push2Pool(GameObject obj)
        {
            GoPoolUtil.Push2Pool(obj, true);
        }
    }
}
