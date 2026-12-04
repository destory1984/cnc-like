using UnityEngine;

namespace Game
{
    [CreateAssetMenu(menuName = "Game/Weapon")]
    public class WeaponDef : ScriptableObject
    {
        public string id;
        public float damage;
        public DamageType damageType;
        public float range;
        public float minRange;
        public float cooldown = 1f;
        public bool canHitGround = true;
        public bool canHitAir;
        public float splashRadius;
        [Tooltip("0 = instant hit")]
        public float projectileSpeed;
        public ImpactSize impactSize;
    }
}
