using System;

namespace Game
{
    /// <summary>
    /// Progress that pays its cost a little at a time. When the wallet runs dry the unpaid
    /// share is dropped and progress stalls until money arrives. Shared by construction and production.
    /// </summary>
    public class BuildProgress
    {
        readonly int cost;
        readonly float seconds;
        float owed;
        float timeFraction;

        public int Paid { get; private set; }
        public float Fraction => cost > 0 ? (float)Paid / cost : timeFraction;
        public bool Done => Fraction >= 1f - 1e-6f;

        public BuildProgress(int cost, float seconds)
        {
            this.cost = Math.Max(0, cost);
            this.seconds = seconds;
        }

        public void Tick(float dt, float speedFactor, Wallet wallet)
        {
            if (Done || dt <= 0f) return;
            float share = seconds <= 0f ? 1f : dt * speedFactor / seconds;
            if (cost == 0)
            {
                timeFraction = Math.Min(1f, timeFraction + share);
                return;
            }
            owed += cost * share;
            int due = Math.Min((int)owed, cost - Paid);
            if (due <= 0) return;
            int paid = wallet.SpendUpTo(due);
            Paid += paid;
            owed -= due;
        }
    }
}
