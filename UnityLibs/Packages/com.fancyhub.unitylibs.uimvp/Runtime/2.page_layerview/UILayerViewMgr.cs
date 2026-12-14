/*************************************************************************************
 * Author  : cunyu.fan
 * Time    : 2021/5/31 17:09:02
 * Title   : 
 * Desc    : 
*************************************************************************************/

using System.Collections.Generic;
using UnityEngine;

namespace FH.UI
{
    public sealed class UILayerViewMgr : IUILayerViewMgr
    {
        private RectTransform _ui_root;
        private List<RectTransform> _layer_nodes;

        public UILayerViewMgr(RectTransform ui_root)
        {
            _ui_root = ui_root;
            _layer_nodes = new List<RectTransform>();
        }

        public void AddLayer(EUIViewLayer layer, string layer_name = null)
        {
            if (_ui_root == null)
            {
                UILog._.E("UI root is null, can't add layer");
                return;
            }
            if (layer < 0)
                return;

            if (layer_name == null)
                layer_name = layer.ToString();

            var go = new GameObject(layer_name);
            go.layer = _ui_root.gameObject.layer;
            var rectTran = go.AddComponent<RectTransform>();
            rectTran.SetParent(_ui_root, false);
            rectTran.anchorMin = Vector2.zero;
            rectTran.anchorMax = Vector2.one;
            rectTran.offsetMin = Vector2.zero;
            rectTran.offsetMax = Vector2.zero;
            rectTran.pivot = new Vector2(0.5f, 0.5f);

            int index = (int)layer;
            for (int i = _layer_nodes.Count; i <= index; i++)
            {
                _layer_nodes.Add(null);
            }

            _layer_nodes[index] = rectTran;
        }

        public RectTransform GetLayer(EUIViewLayer layer)
        {
            if (layer < 0 || (int)layer >= _layer_nodes.Count)
                return null;
            return _layer_nodes[(int)layer];
        }

    }
}
