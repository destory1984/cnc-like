using UnityEngine;

namespace Game
{
    /// <summary>Unfolds a mobile HQ into a finished headquarters where it stands.</summary>
    [RequireComponent(typeof(Unit))]
    public class Deployer : MonoBehaviour
    {
        Unit unit;

        void Awake() => unit = GetComponent<Unit>();

        /// <summary>Checks map, overlap and obstacles (not base radius: this founds a new base).</summary>
        public PlacementResult TryDeploy()
        {
            var def = unit.Def as DeployableDef;
            if (def == null || def.deploysTo == null || unit.Health.IsDead) return PlacementResult.Blocked;
            Vector3 pos = transform.position;
            var result = Builder.CheckFootprint(unit.Team, def.deploysTo, pos, needOwnNearby: false,
                ignore: GetComponentInChildren<Collider>());
            if (result != PlacementResult.Ok) return result;
            UnitRegistry.Unregister(unit);
            gameObject.SetActive(false);
            BuildingFactory.Spawn(def.deploysTo, unit.Team, pos, underConstruction: false);
            Destroy(gameObject);
            return PlacementResult.Ok;
        }
    }
}
