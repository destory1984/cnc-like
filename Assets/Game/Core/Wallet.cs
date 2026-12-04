using System;

namespace Game
{
    public class Wallet
    {
        public int Credits { get; private set; }

        /// <summary>Raised with the signed change in credits.</summary>
        public event Action<int> Changed;

        public void Add(int amount)
        {
            if (amount <= 0) return;
            Credits += amount;
            Changed?.Invoke(amount);
        }

        public bool TrySpend(int amount)
        {
            if (amount <= 0 || amount > Credits) return false;
            Credits -= amount;
            Changed?.Invoke(-amount);
            return true;
        }

        /// <summary>Pays as much of amount as is available; returns what was paid.</summary>
        public int SpendUpTo(int amount)
        {
            if (amount <= 0 || Credits == 0) return 0;
            int paid = Math.Min(amount, Credits);
            Credits -= paid;
            Changed?.Invoke(-paid);
            return paid;
        }
    }
}
