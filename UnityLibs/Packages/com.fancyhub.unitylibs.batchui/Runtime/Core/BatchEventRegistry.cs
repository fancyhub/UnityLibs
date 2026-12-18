/*************************************************************************************
 * Author  : cunyu.fan
 * Time    : 2026/12/17
 * Title   : 
 * Desc    : 
*************************************************************************************/

using System.Collections.Generic;

namespace FH.BatchUI
{
    // Removals leave holes while dispatching so callbacks can disable or enable
    // other graphics without changing the indices being visited.
    internal sealed class BatchEventRegistry<T> where T : class
    {
        private readonly List<T> m_Items = new List<T>();
        private readonly Dictionary<T, int> m_Indices = new Dictionary<T, int>();
        private int m_DispatchDepth;
        private bool m_HasHoles;

        internal T this[int index] => m_Items[index];

        internal void Add(T item)
        {
            if (m_Indices.ContainsKey(item)) return;
            m_Indices.Add(item, m_Items.Count);
            m_Items.Add(item);
        }

        internal void Remove(T item)
        {
            if (!m_Indices.TryGetValue(item, out int index)) return;
            m_Indices.Remove(item);
            if (m_DispatchDepth != 0)
            {
                m_Items[index] = null;
                m_HasHoles = true;
                return;
            }

            int last = m_Items.Count - 1;
            if (index != last)
            {
                T moved = m_Items[last];
                m_Items[index] = moved;
                m_Indices[moved] = index;
            }
            m_Items.RemoveAt(last);
        }

        internal int BeginDispatch()
        {
            ++m_DispatchDepth;
            return m_Items.Count;
        }

        internal void EndDispatch()
        {
            if (--m_DispatchDepth != 0 || !m_HasHoles) return;
            int write = 0;
            for (int read = 0; read < m_Items.Count; ++read)
            {
                T item = m_Items[read];
                if (item == null) continue;
                m_Items[write] = item;
                m_Indices[item] = write++;
            }
            m_Items.RemoveRange(write, m_Items.Count - write);
            m_HasHoles = false;
        }
    }
}
