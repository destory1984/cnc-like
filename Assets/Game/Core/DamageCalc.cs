namespace Game
{
    public static class DamageCalc
    {
        public static float PerHit(WeaponDef w, ArmorType a, DamageTable t) =>
            w == null ? 0f : w.damage * t.Multiplier(w.damageType, a);

        public static float Dps(WeaponDef w, ArmorType a, DamageTable t) =>
            w == null || w.cooldown <= 0f ? 0f : PerHit(w, a, t) / w.cooldown;

        public static bool CanHit(WeaponDef w, bool targetIsAir) =>
            w != null && (targetIsAir ? w.canHitAir : w.canHitGround);
    }
}
