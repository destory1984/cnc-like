using UnityEngine;

namespace Game
{
    /// <summary>A vehicle that unfolds into a building (the mobile HQ).</summary>
    [CreateAssetMenu(menuName = "Game/Deployable")]
    public class DeployableDef : UnitDef
    {
        public BuildingDef deploysTo;
    }
}
