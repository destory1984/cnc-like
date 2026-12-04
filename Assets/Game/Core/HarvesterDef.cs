using UnityEngine;

namespace Game
{
    [CreateAssetMenu(menuName = "Game/Harvester")]
    public class HarvesterDef : UnitDef
    {
        public int capacity = 200;
        [Tooltip("Minerals per second while mining")]
        public float mineRate = 25f;
        public float unloadSeconds = 1f;
    }
}
