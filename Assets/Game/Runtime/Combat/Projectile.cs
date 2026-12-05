using System.Collections.Generic;
using UnityEngine;

namespace Game
{
    /// <summary>
    /// Direct-fire shells follow their target; splash shells fly to a fixed ground point.
    /// </summary>
    public class Projectile : MonoBehaviour
    {
        const float SplashEdgeFactor = 0.5f;
        static readonly List<Unit> Buffer = new List<Unit>();

        WeaponDef weapon;
        int team;
        Unit target;
        Vector3 point;

        /// <summary>Raised on impact with the weapon and the impact point.</summary>
        public static event System.Action<WeaponDef, Vector3> Impact;

        public static void Launch(WeaponDef w, int team, Vector3 from, Unit target)
        {
            if (w.projectileSpeed <= 0f)
            {
                Detonate(w, team, target.AimPoint, target);
                return;
            }
            var go = new GameObject("Projectile");
            go.transform.position = from;
            var p = go.AddComponent<Projectile>();
            p.weapon = w; p.team = team; p.target = target;
            p.point = w.splashRadius > 0f ? target.transform.position : target.AimPoint;
            var vis = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(vis.GetComponent<Collider>());
            vis.transform.SetParent(go.transform, false);
            vis.transform.localScale = Vector3.one * (w.impactSize == ImpactSize.Large ? 0.5f : 0.25f);
            p.UpdateLayer();
        }

        /// <summary>Shells are drawn only where the local player has sight.</summary>
        void UpdateLayer()
        {
            int layer = FogPresenter.PositionShownToLocal(transform.position) ? 0 : FogPresenter.HiddenLayer;
            if (gameObject.layer == layer) return;
            gameObject.layer = layer;
            foreach (Transform c in transform) c.gameObject.layer = layer;
        }

        void Update()
        {
            if (weapon.splashRadius <= 0f && target != null) point = target.AimPoint;
            Vector3 pos = Vector3.MoveTowards(transform.position, point, weapon.projectileSpeed * Time.deltaTime);
            transform.position = pos;
            UpdateLayer();
            if ((pos - point).sqrMagnitude < 0.01f)
            {
                Detonate(weapon, team, point, target);
                Destroy(gameObject);
            }
        }

        /// <summary>Applies a weapon's hit at a point: splash to ground enemies around it, or direct damage to the target.</summary>
        public static void Detonate(WeaponDef w, int team, Vector3 at, Unit target)
        {
            Impact?.Invoke(w, at);
            var table = CombatRules.Table;
            if (w.splashRadius > 0f)
            {
                UnitRegistry.EnemiesInRange(team, at, w.splashRadius, Buffer);
                foreach (var u in Buffer)
                {
                    if (u.IsAir) continue;
                    float d = TargetSelector.FlatDistance(at, u.transform.position);
                    float falloff = Mathf.Lerp(1f, SplashEdgeFactor, d / w.splashRadius);
                    u.Health.TakeDamage(DamageCalc.PerHit(w, u.Def.armor, table) * falloff);
                }
            }
            else if (target != null && !target.Health.IsDead)
            {
                target.Health.TakeDamage(DamageCalc.PerHit(w, target.Def.armor, table));
            }
        }
    }
}
