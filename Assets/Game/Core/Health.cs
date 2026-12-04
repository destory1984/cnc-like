using System;

namespace Game
{
    public class Health
    {
        public float Max { get; }
        public float Current { get; private set; }
        public bool IsDead { get; private set; }
        public float Fraction => Max <= 0f ? 0f : Current / Max;

        /// <summary>Raised with the amount of health actually lost.</summary>
        public event Action<float> Damaged;
        public event Action Died;

        public Health(float max) : this(max, max) { }

        public Health(float max, float start)
        {
            Max = max;
            Current = Math.Max(0f, Math.Min(start, max));
        }

        /// <summary>Adds health up to Max (used while a building rises). Ignored once dead.</summary>
        public void Restore(float amount)
        {
            if (IsDead || amount <= 0f) return;
            Current = Math.Min(Max, Current + amount);
        }

        public void TakeDamage(float amount)
        {
            if (IsDead || amount <= 0f) return;
            float lost = Math.Min(amount, Current);
            Current -= lost;
            Damaged?.Invoke(lost);
            if (Current <= 0f)
            {
                Current = 0f;
                IsDead = true;
                Died?.Invoke();
            }
        }
    }
}
