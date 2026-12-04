using UnityEngine;

namespace Game
{
    /// <summary>A structure. Shares UnitDef so buildings reuse health, targeting and feedback.</summary>
    [CreateAssetMenu(menuName = "Game/Building")]
    public class BuildingDef : UnitDef
    {
        [Tooltip("Positive produces power, negative consumes it")]
        public int power;
        public BuildingKind kind;
        public UnitDef[] produces;
        public BuildingDef[] requires;
        [Tooltip("Where produced units appear, relative to the building center")]
        public Vector3 exitOffset;
        [Tooltip("Unit granted when construction completes (refinery's harvester)")]
        public HarvesterDef freeUnit;

        BuildingDef()
        {
            armor = ArmorType.Building;
            shape = PlaceholderShape.Box;
        }
    }
}
