using UnityEngine;

namespace Game
{
    /// <summary>
    /// Ordered suicide attack: the drone dives at a unit (or a ground point), sets off its charge and is gone.
    /// A target that dies or slips out of sight is struck at the spot where it was last seen.
    /// </summary>
    [RequireComponent(typeof(Unit))]
    public class DroneStrike : MonoBehaviour
    {
        public const float SpeedFactor = 1.6f;
        public const float TriggerDistance = 1.5f;
        const float DiveHeight = 2f;

        public bool Active { get; private set; }

        Unit unit;
        Unit target;
        Vector3 point;
        bool done;

        void Awake() => unit = GetComponent<Unit>();

        public void Begin(Unit t, Vector3 p)
        {
            if (done || unit.Def == null || unit.Def.special == null) return;
            target = t;
            point = t != null ? t.transform.position : p;
            Active = true;
            // The strike run moves the drone itself; the cruise mover would fight it.
            var air = GetComponent<AirMover>();
            if (air != null) air.enabled = false;
        }

        void Update()
        {
            if (!Active || done || unit.Health.IsDead) return;
            if (target != null && !target.Health.IsDead && Visibility.Current.IsVisibleTo(unit.Team, target.transform.position))
                point = target.transform.position;
            else
                target = null;

            var pos = transform.position;
            var to = new Vector3(point.x - pos.x, 0f, point.z - pos.z);
            float dist = to.magnitude;
            if (dist <= TriggerDistance)
            {
                Detonate();
                return;
            }
            // Fly the run directly; the cruise mover is too gentle for a dive.
            float step = unit.Def.speed * SpeedFactor * Time.deltaTime;
            var next = pos + to / dist * Mathf.Min(step, dist);
            next.y = Mathf.MoveTowards(pos.y, DiveHeight, 6f * Time.deltaTime);
            transform.position = next;
            transform.rotation = Quaternion.LookRotation(to / dist);
        }

        void Detonate()
        {
            done = true;
            Active = false;
            var at = new Vector3(point.x, 0f, point.z);
            Projectile.Detonate(unit.Def.special, unit.Team, at, target);
            unit.Health.TakeDamage(unit.Health.Max * 10f);
        }
    }
}
