using UnityEngine;
using UnityEngine.AI;

namespace Game
{
    public static class BuildingFactory
    {
        public const float ConstructionStartHp = 0.05f;

        public static Building Spawn(BuildingDef def, int team, Vector3 pos, bool underConstruction)
        {
            var go = new GameObject($"{def.id}-t{team}");
            go.transform.position = new Vector3(pos.x, 0f, pos.z);
            var unit = go.AddComponent<Unit>();
            unit.Init(def, team, underConstruction ? def.maxHp * ConstructionStartHp : def.maxHp);

            var obstacle = go.AddComponent<NavMeshObstacle>();
            obstacle.shape = NavMeshObstacleShape.Box;
            obstacle.size = def.size;
            obstacle.center = new Vector3(0f, def.size.y * 0.5f, 0f);
            obstacle.carving = true;
            obstacle.carveOnlyStationary = false;

            go.AddComponent<HitFlash>().Bind(unit);
            go.AddComponent<HealthBar>().Bind(unit);
            // Add the weapon after Unit: WeaponController requires Unit and would otherwise add an empty one.
            if (def.weapon != null)
            {
                var weapon = go.AddComponent<WeaponController>();
                go.AddComponent<MuzzleFlash>().Bind(weapon, def.weapon);
            }

            var b = go.AddComponent<Building>();
            b.Init(unit, def);
            if (def.produces != null && def.produces.Length > 0) go.AddComponent<Producer>().Init(b);
            if (!underConstruction) b.Complete();
            FogPresenter.HideIfUnseen(unit);
            return b;
        }
    }
}
