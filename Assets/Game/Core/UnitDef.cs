using UnityEngine;

namespace Game
{
    [CreateAssetMenu(menuName = "Game/Unit")]
    public class UnitDef : ScriptableObject
    {
        public string id;
        public string displayName;
        public int cost;
        public float maxHp = 100f;
        public ArmorType armor;
        public float speed = 4f;
        public float sightRange = 10f;
        public bool isAir;
        public float flyHeight;
        [Tooltip("May be null (unit has no automatic weapon)")]
        public WeaponDef weapon;
        public PlaceholderShape shape;
        public Vector3 size = Vector3.one;
        public ImpactSize deathSize;
        [Tooltip("Seconds to produce or construct at full power")]
        public float buildSeconds = 5f;
        [Tooltip("Shots before rearming at an airfield; 0 = unlimited")]
        public int ammo;
        [Tooltip("Seconds to reload one shot on an airfield pad")]
        public float rearmSecondsPerShot = 0.5f;
        [Tooltip("Weapon used only by an explicit order (drone strike); never fired automatically")]
        public WeaponDef special;
    }
}
