using System;
using System.Collections.Generic;

namespace Game
{
    /// <summary>Up to five units; only the front item progresses, paying as it goes.</summary>
    public class ProductionQueue
    {
        public const int MaxItems = 5;

        readonly List<UnitDef> items = new List<UnitDef>();
        BuildProgress current;

        public IReadOnlyList<UnitDef> Items => items;
        public float CurrentFraction => current?.Fraction ?? 0f;
        public event Action<UnitDef> Completed;

        public bool Enqueue(UnitDef u)
        {
            if (u == null || items.Count >= MaxItems) return false;
            items.Add(u);
            return true;
        }

        /// <summary>Removes the last item, refunding what was paid for it.</summary>
        public bool CancelLast(Wallet refundTo)
        {
            if (items.Count == 0) return false;
            if (items.Count == 1 && current != null)
            {
                refundTo.Add(current.Paid);
                current = null;
            }
            items.RemoveAt(items.Count - 1);
            return true;
        }

        public void Tick(float dt, float speed, Wallet wallet)
        {
            if (items.Count == 0) return;
            var front = items[0];
            if (current == null) current = new BuildProgress(front.cost, front.buildSeconds);
            current.Tick(dt, speed, wallet);
            if (!current.Done) return;
            items.RemoveAt(0);
            current = null;
            Completed?.Invoke(front);
        }
    }
}
