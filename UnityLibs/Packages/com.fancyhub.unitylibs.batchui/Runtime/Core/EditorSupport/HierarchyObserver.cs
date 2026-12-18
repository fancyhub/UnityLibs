/*************************************************************************************
 * Author  : cunyu.fan
 * Time    : 2026/12/17
 * Title   : 
 * Desc    : 
*************************************************************************************/

#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;

namespace FH.BatchUI
{
    /// <summary>Tracks container order for the edit-mode preview only.</summary>
    internal sealed class HierarchyObserver
    {
        private struct Container
        {
            public Transform parent;
            public int sibling;
            public bool changed;
        }

        private readonly BatchCanvas m_Owner;
        private readonly Transform m_Root;
        private Dictionary<Transform, Container> m_Previous = new Dictionary<Transform, Container>();
        private Dictionary<Transform, Container> m_Current = new Dictionary<Transform, Container>();

        internal HierarchyObserver(BatchCanvas owner)
        {
            m_Owner = owner;
            m_Root = owner.transform;
        }

        internal void BeginCheck()
        {
            (m_Previous, m_Current) = (m_Current, m_Previous);
            m_Current.Clear();
        }

        // The graphic handles its own sibling index. Read each shared ancestor once
        // and report its change to every affected graphic, even across layers.
        internal bool Observe(BatchGraphic graphic)
        {
            Transform node = graphic.rectTransform;
            if (node == m_Root) return true;

            bool changed = false;
            node = node.parent;
            while (node != null && node != m_Root)
            {
                if (!m_Current.TryGetValue(node, out Container state))
                {
                    state.parent = node.parent;
                    state.sibling = node.GetSiblingIndex();
                    state.changed = !m_Previous.TryGetValue(node, out Container previous) ||
                                    previous.parent != state.parent || previous.sibling != state.sibling;
                    m_Current.Add(node, state);
                }
                changed |= state.changed;
                node = state.parent;
            }

            if (changed) m_Owner.NotifyChanged(graphic, BatchGraphicChange.Hierarchy);
            return node == m_Root;
        }
    }
}
#endif
