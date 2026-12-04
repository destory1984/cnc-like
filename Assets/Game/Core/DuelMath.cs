namespace Game
{
    /// <summary>
    /// Rough equal-cost duel used only to check counter directions.
    /// Ignores range, splash and movement.
    /// </summary>
    public static class DuelMath
    {
        /// <returns>0 if a wins, 1 if b wins, -1 if neither can damage the other.</returns>
        public static int EqualCostWinner(UnitDef a, UnitDef b, DamageTable t, int budget)
        {
            int na = System.Math.Max(1, budget / System.Math.Max(1, a.cost));
            int nb = System.Math.Max(1, budget / System.Math.Max(1, b.cost));
            float ta = TimeToKill(a, na, b, nb, t);
            float tb = TimeToKill(b, nb, a, na, t);
            if (float.IsPositiveInfinity(ta) && float.IsPositiveInfinity(tb)) return -1;
            return ta < tb ? 0 : 1;
        }

        static float TimeToKill(UnitDef attacker, int nAtt, UnitDef target, int nTarget, DamageTable t)
        {
            if (!DamageCalc.CanHit(attacker.weapon, target.isAir)) return float.PositiveInfinity;
            float dps = DamageCalc.Dps(attacker.weapon, target.armor, t) * nAtt;
            return dps <= 0f ? float.PositiveInfinity : nTarget * target.maxHp / dps;
        }
    }
}
