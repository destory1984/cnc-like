using System;
using System.Collections.Generic;

namespace Game
{
    /// <summary>Current selection plus control groups 0-9.</summary>
    public class SelectionSet<T> where T : class
    {
        public const int GroupCount = 10;

        readonly List<T> items = new List<T>();
        readonly List<T>[] groups = new List<T>[GroupCount];
        readonly Func<T, bool> isDead;

        public IReadOnlyList<T> Items => items;
        public event Action Changed;

        public SelectionSet(Func<T, bool> isDead = null) => this.isDead = isDead;

        public void Replace(IEnumerable<T> next)
        {
            items.Clear();
            AddRange(next);
            Changed?.Invoke();
        }

        public void Add(IEnumerable<T> more)
        {
            AddRange(more);
            Changed?.Invoke();
        }

        public void Toggle(T item)
        {
            if (item == null) return;
            if (!items.Remove(item)) items.Add(item);
            Changed?.Invoke();
        }

        public void Clear()
        {
            if (items.Count == 0) return;
            items.Clear();
            Changed?.Invoke();
        }

        public void RemoveDead(Func<T, bool> dead)
        {
            if (items.RemoveAll(i => dead(i)) > 0) Changed?.Invoke();
        }

        public void SaveGroup(int slot) => groups[slot] = new List<T>(items);

        public void RecallGroup(int slot)
        {
            var g = groups[slot];
            if (g == null) return;
            if (isDead != null) g.RemoveAll(i => isDead(i));
            Replace(g);
        }

        void AddRange(IEnumerable<T> src)
        {
            foreach (var i in src)
                if (i != null && !items.Contains(i)) items.Add(i);
        }
    }
}
