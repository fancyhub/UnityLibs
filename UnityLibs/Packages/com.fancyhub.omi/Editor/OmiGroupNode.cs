/*************************************************************************************
 * Author  : cunyu.fan
 * Title   : Omi Group Node
 * Desc    : Hierarchical layout tree node for Omi Inspector groups and members
*************************************************************************************/

using System;
using System.Collections.Generic;
using UnityEngine;

namespace FH.Omi.Editor
{
    public readonly struct OmiLayoutItem
    {
        public readonly OmiMemberInfo Member;
        public readonly OmiGroupNode Group;

        public bool IsGroup => Group != null;
        public float Order => IsGroup ? Group.Order : Member.Order;
        public int DeclarationIndex => IsGroup ? Group.FirstDeclarationIndex : Member.DeclarationIndex;

        public OmiLayoutItem(OmiMemberInfo member)
        {
            Member = member;
            Group = null;
        }

        public OmiLayoutItem(OmiGroupNode group)
        {
            Member = null;
            Group = group;
        }
    }

    public sealed class OmiGroupNode
    {
        public readonly string Name;
        public readonly string FullPath;

        private readonly List<OmiLayoutItem> _Items = new List<OmiLayoutItem>();
        private List<OmiGroupNode> _Children;
        private List<OmiMemberInfo> _DirectMembers;
        private List<GroupAttribute> _ConditionAttributes;
        private GroupAttribute _Attribute;
        private string[] _TabNames;
        private int _FirstDeclarationIndex;

        public OmiGroupNode(string name, string fullPath = null, int firstDeclarationIndex = int.MaxValue)
        {
            Name = name;
            FullPath = string.IsNullOrEmpty(fullPath) ? name : fullPath;
            _FirstDeclarationIndex = firstDeclarationIndex;
        }

        public GroupAttribute GroupAttr => _Attribute;
        public List<OmiLayoutItem> Items => _Items;
        public List<OmiMemberInfo> DirectMembers => _DirectMembers;
        public List<OmiGroupNode> Children => _Children;
        public List<GroupAttribute> ConditionAttributes => _ConditionAttributes;
        public float Order => _Attribute != null ? _Attribute.Order : 0f;
        public int FirstDeclarationIndex => _FirstDeclarationIndex;

        public string[] Tabs
        {
            get
            {
                if (_TabNames != null)
                    return _TabNames;

                if (_Children == null || _Children.Count == 0)
                    return null;

                _TabNames = new string[_Children.Count];
                for (int i = 0; i < _Children.Count; i++)
                    _TabNames[i] = _Children[i].Name;
                return _TabNames;
            }
        }

        public void RegisterGroup(GroupAttribute attr, int declarationIndex)
        {
            if (attr == null || string.IsNullOrEmpty(attr.Path))
                return;

            if (attr is TabGroupAttribute tabAttr)
            {
                var tabContainer = _GetOrCreatePath(tabAttr.TabGroupName, declarationIndex);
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

            var node = _GetOrCreatePath(attr.Path, declarationIndex);
            if (declarationIndex < node._FirstDeclarationIndex)
                node._FirstDeclarationIndex = declarationIndex;

            if (attr is ShowIfGroupAttribute || attr is HideIfGroupAttribute)
            {
                if (node._ConditionAttributes == null)
                    node._ConditionAttributes = new List<GroupAttribute>();
                node._ConditionAttributes.Add(attr);
                if (node._Attribute == null)
                    node._Attribute = attr;
            }
            else if (node._Attribute == null || node._Attribute is ShowIfGroupAttribute || node._Attribute is HideIfGroupAttribute)
            {
                node._Attribute = attr;
            }
            _TabNames = null;
        }

        public void AddMember(string path, OmiMemberInfo member)
        {
            if (member == null)
                return;

            var node = _FindPath(path);
            if (node == null)
            {
                Debug.LogWarning($"[Omi] Cannot find group path: {path}");
                return;
            }

            if (node._DirectMembers == null)
                node._DirectMembers = new List<OmiMemberInfo>();
            node._DirectMembers.Add(member);
            node._Items.Add(new OmiLayoutItem(member));
            if (member.DeclarationIndex < node._FirstDeclarationIndex)
                node._FirstDeclarationIndex = member.DeclarationIndex;
        }

        public void SortRecursive()
        {
            if (_DirectMembers != null && _DirectMembers.Count > 1)
            {
                _DirectMembers.Sort((a, b) =>
                {
                    int cmp = a.Order.CompareTo(b.Order);
                    return cmp != 0 ? cmp : a.DeclarationIndex.CompareTo(b.DeclarationIndex);
                });
            }

            if (_Children != null && _Children.Count > 0)
            {
                foreach (var child in _Children)
                    child.SortRecursive();

                _Children.Sort((a, b) =>
                {
                    int cmp = a.Order.CompareTo(b.Order);
                    return cmp != 0 ? cmp : a._FirstDeclarationIndex.CompareTo(b._FirstDeclarationIndex);
                });
                _TabNames = null;
            }

            if (_Items.Count > 1)
            {
                _Items.Sort((a, b) =>
                {
                    int cmp = a.Order.CompareTo(b.Order);
                    return cmp != 0 ? cmp : a.DeclarationIndex.CompareTo(b.DeclarationIndex);
                });
            }
        }

        private OmiGroupNode _GetOrCreatePath(string path, int declarationIndex)
        {
            return _TraversePath(path, true, declarationIndex);
        }

        private OmiGroupNode _FindPath(string path)
        {
            return _TraversePath(path, false, int.MaxValue);
        }

        private OmiGroupNode _TraversePath(string path, bool createMissing, int declarationIndex)
        {
            if (string.IsNullOrEmpty(path))
                return this;

            string[] segments = path.Split(new[] { '/' }, StringSplitOptions.RemoveEmptyEntries);
            if (segments.Length == 0)
                return this;

            OmiGroupNode current = this;
            string accPath = string.Empty;

            foreach (var segment in segments)
            {
                accPath = string.IsNullOrEmpty(accPath) ? segment : $"{accPath}/{segment}";
                OmiGroupNode child = current._FindChild(segment);
                if (child == null)
                {
                    if (!createMissing)
                        return null;

                    if (current._Children == null)
                        current._Children = new List<OmiGroupNode>();
                    child = new OmiGroupNode(segment, accPath, declarationIndex);
                    current._Children.Add(child);
                    current._Items.Add(new OmiLayoutItem(child));
                    current._TabNames = null;
                }
                else if (declarationIndex < child._FirstDeclarationIndex)
                {
                    child._FirstDeclarationIndex = declarationIndex;
                }
                current = child;
            }

            return current;
        }

        private OmiGroupNode _FindChild(string name)
        {
            if (_Children == null)
                return null;

            for (int i = 0; i < _Children.Count; i++)
            {
                if (_Children[i].Name == name)
                    return _Children[i];
            }
            return null;
        }
    }
}
