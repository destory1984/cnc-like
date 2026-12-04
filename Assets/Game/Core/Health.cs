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

        public Health(float max)
        {
            Max = max;
            Current = max;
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
