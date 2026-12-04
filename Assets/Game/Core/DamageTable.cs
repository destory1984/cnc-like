using System;
using UnityEngine;

namespace Game
{
    /// <summary>Damage multiplier per (DamageType, ArmorType), stored row-major by DamageType.</summary>
    [CreateAssetMenu(menuName = "Game/Damage Table")]
    public class DamageTable : ScriptableObject
    {
        public static readonly int Rows = Enum.GetValues(typeof(DamageType)).Length;
        public static readonly int Cols = Enum.GetValues(typeof(ArmorType)).Length;
        public static int Size => Rows * Cols;

        public float[] values = new float[Size];

        public float Multiplier(DamageType d, ArmorType a)
        {
            if (values == null || values.Length != Size)
                throw new InvalidOperationException($"DamageTable '{name}' needs {Size} values");
            return values[(int)d * Cols + (int)a];
        }

        public void Set(DamageType d, ArmorType a, float v)
        {
            if (values == null || values.Length != Size) values = new float[Size];
            values[(int)d * Cols + (int)a] = v;
        }
    }
}
