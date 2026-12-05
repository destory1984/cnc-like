using UnityEngine;

namespace Game
{
    /// <summary>Straight-line flight at fixed altitude; ignores terrain and NavMesh.</summary>
    public class AirMover : MonoBehaviour, IMover
    {
        const float Accel = 12f;
        const float ArriveRadius = 0.3f;
        const float SeparationRadius = 1.5f;
        const float SeparationStrength = 3f;

        float maxSpeed;
        float height;
        float cruiseHeight;
        Vector3 velocity;
        Vector3 dest;
        bool moving;

        public bool IsMoving => moving;
        public float StoppingRadius => ArriveRadius;

        public void Configure(UnitDef def)
        {
            maxSpeed = def.speed;
            height = cruiseHeight = def.flyHeight;
            var p = transform.position;
            transform.position = new Vector3(p.x, height, p.z);
        }

        public void MoveTo(Vector3 target)
        {
            dest = new Vector3(target.x, height, target.z);
            moving = true;
        }

        /// <summary>Climb or descend to this height (landing on a pad, a low strike run).</summary>
        public void SetAltitude(float h)
        {
            height = h;
            if (moving) dest.y = h;
        }

        public void ResetAltitude() => SetAltitude(cruiseHeight);

        public void Stop()
        {
            moving = false;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            Vector3 pos = transform.position;
            Vector3 desired = Vector3.zero;
            if (moving)
            {
                Vector3 to = dest - pos;
                to.y = 0f;
                float dist = to.magnitude;
                if (dist <= ArriveRadius)
                {
                    moving = false;
                }
                else
                {
                    float speed = Mathf.Min(maxSpeed, Mathf.Sqrt(2f * Accel * dist));
                    desired = to / dist * speed;
                    if (desired.sqrMagnitude > 0.01f)
                        transform.rotation = Quaternion.RotateTowards(transform.rotation,
                            Quaternion.LookRotation(desired), 360f * dt);
                }
            }
            desired += Separation(pos);
            velocity = Vector3.MoveTowards(velocity, desired, Accel * dt);
            pos += velocity * dt;
            pos.y = Mathf.MoveTowards(pos.y, height, 4f * dt);
            transform.position = pos;
        }

        Vector3 Separation(Vector3 pos)
        {
            Vector3 push = Vector3.zero;
            foreach (var u in UnitRegistry.All)
            {
                if (u == null || !u.IsAir || u.transform == transform) continue;
                Vector3 d = pos - u.transform.position;
                d.y = 0f;
                float m = d.magnitude;
                if (m > 1e-3f && m < SeparationRadius) push += d / m * (SeparationRadius - m) * SeparationStrength;
            }
            return push;
        }
    }
}
