/*************************************************************************************
 * Author  : cunyu.fan
 * Title   : Group Node
 * Desc    : Hierarchical layout tree node for Omi Inspector groups and members
*************************************************************************************/

using System;
using System.Collections.Generic;
using UnityEngine;

namespace FH.Omi.Editor
{
    public sealed class GroupNode
    {
        public readonly string Name;
        public readonly string FullPath;

        private List<GroupNode> _Children;
        private List<MyMemberInfo> _Members;
        private GroupAttribute _Attribute;
        private string[] _Tabs;
        private Dictionary<string, object> _UserData;
        private int _CreationIndex;

        public GroupNode(string name, string fullPath = null, int creationIndex = 0)
        {
            Name = name;
            FullPath = string.IsNullOrEmpty(fullPath) ? name : fullPath;
            _CreationIndex = creationIndex;
        }

        public T GetUserData<T>(string name)
        {
            if (_UserData == null)
            {
                return default;
            }
            if (!_UserData.TryGetValue(name, out var value))
                return default;

            if (value is T t)
                return t;
            return default;
        }

        public void SetUserData<T>(string name, T data)
        {
            if (_UserData == null)
                _UserData = new Dictionary<string, object>();
            _UserData[name] = data;
        }


        public GroupAttribute GroupAttr => _Attribute;
        public List<MyMemberInfo> Members => _Members;
        public List<GroupNode> Children => _Children;
        public float Order => _Attribute != null ? _Attribute.Order : 0f;
        public int CreationIndex => _CreationIndex;
        public string[] Tabs
        {
            get
            {
                if (_Tabs != null)
                    return _Tabs;

                if (_Children == null || _Children.Count == 0)
                    return null;

                _Tabs = new string[_Children.Count];
                for (int i = 0; i < _Children.Count; i++)
                    _Tabs[i] = _Children[i].Name;
                return _Tabs;
            }
        }


        public void AddChildWithAttribute(GroupAttribute attr)
        {
            if (attr == null || string.IsNullOrEmpty(attr.Path))
                return;

            if (attr is TabGroupAttribute tabAttr)
            {
                var tabContainer = _FindNodeByPath(tabAttr.TabGroupName, true);
                if (tabContainer._Attribute == null)
                {
                    tabContainer._Attribute = new GroupAttribute(tabAttr.TabGroupName)
                    {
                        TabChild = true,
                        Style = EGroupStyle.None,
                        Order = tabAttr.Order,
                    };
                }
                else
                {
                    tabContainer._Attribute.TabChild = true;
                }
            }

            var node = _FindNodeByPath(attr.Path, true);
            if (node._Attribute == null)
                node._Attribute = attr;
            _Tabs = null;
        }

        public void SortTree()
        {
            if (_Members != null && _Members.Count > 1)
            {
                _Members.Sort((a, b) =>
                {
                    int cmp = a.Order.CompareTo(b.Order);
                    return cmp != 0 ? cmp : a.DeclarationIndex.CompareTo(b.DeclarationIndex);
                });
            }

            if (_Children != null && _Children.Count > 0)
            {
                _Children.Sort((a, b) =>
                {
                    int cmp = a.Order.CompareTo(b.Order);
                    return cmp != 0 ? cmp : a.CreationIndex.CompareTo(b.CreationIndex);
                });
                _Tabs = null;
                foreach (var child in _Children)
                    child.SortTree();
            }
        }

        public void AddMember(string path, MyMemberInfo member)
        {
            if (member == null)
                return;
            var node = _FindNodeByPath(path, false);
            if (node == null)
            {
                Debug.LogWarning($"[Omi] Cannot find group path: {path}");
                return;
            }
            if (node._Members == null)
                node._Members = new List<MyMemberInfo>();
            node._Members.Add(member);
        }

        private GroupNode _FindNodeByPath(string path, bool autoCreate)
        {
            if (string.IsNullOrEmpty(path))
                return this;
            var parts = path.Split('/', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0)
                return this;

            GroupNode ret = this;
            string accPath = string.Empty;
            foreach (var name in parts)
            {
                accPath = string.IsNullOrEmpty(accPath) ? name : $"{accPath}/{name}";
                GroupNode child = ret._FindChild(name);
                if (child != null)
                {
                    ret = child;
                    continue;
                }

                if (!autoCreate)
                    return null;

                if (ret._Children == null)
                    ret._Children = new List<GroupNode>();
                child = new GroupNode(name, accPath, ret._Children.Count);
                ret._Children.Add(child);
                ret._Tabs = null;
                ret = child;
            }

            return ret;
        }

        private GroupNode _FindChild(string name)
        {
            if (_Children == null)
                return null;

            foreach (var p in _Children)
            {
                if (p.Name == name)
                    return p;
            }
            return null;
        }
    }
}
