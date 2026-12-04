using System;

namespace Game
{
    public class PowerGrid
    {
        public const float LowPowerSpeed = 0.5f;

        public int Produced { get; private set; }
        public int Consumed { get; private set; }
        public bool IsLow => Consumed > Produced;
        public float SpeedFactor => IsLow ? LowPowerSpeed : 1f;
        public event Action Changed;

        /// <summary>Positive values produce power, negative values consume it.</summary>
        public void Add(int power)
        {
            if (power > 0) Produced += power; else Consumed -= power;
            Changed?.Invoke();
        }

        public void Remove(int power)
        {
            if (power > 0) Produced = Math.Max(0, Produced - power); else Consumed = Math.Max(0, Consumed + power);
            Changed?.Invoke();
        }
    }
}
