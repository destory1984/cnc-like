using UnityEngine;
using UnityEngine.AI;

namespace Game
{
    /// <summary>Assembles a unit GameObject: movement first, then the Unit shell.</summary>
    public static class UnitFactory
    {
        public static Unit Spawn(UnitDef def, int team, Vector3 pos)
        {
            var go = new GameObject($"{def.id}-t{team}");
            go.transform.position = pos;
            if (def.isAir)
            {
                go.AddComponent<AirMover>().Configure(def);
            }
            else
            {
                go.AddComponent<NavMeshAgent>();
                go.AddComponent<GroundMover>().Configure(def);
            }
            var u = go.AddComponent<Unit>();
            u.Init(def, team);
            if (def is HarvesterDef) go.AddComponent<Harvester>();
            if (def is DeployableDef) go.AddComponent<Deployer>();
            if (def.ammo > 0) go.AddComponent<HeliAmmo>().Init(def);
            if (def.special != null) go.AddComponent<DroneStrike>();
            go.AddComponent<HitFlash>().Bind(u);
            go.AddComponent<HealthBar>().Bind(u);
            if (def.weapon != null)
            {
                var w = go.AddComponent<WeaponController>();
                go.AddComponent<MuzzleFlash>().Bind(w, def.weapon);
            }
            FogPresenter.HideIfUnseen(u);
            return u;
        }
    }
}
