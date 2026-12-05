using UnityEngine;
using UnityEngine.AI;

namespace Game
{
    /// <summary>NavMeshAgent movement with a "close enough" rule so crowds stop instead of jostling.</summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public class GroundMover : MonoBehaviour, IMover
    {
        const float ArriveRadius = 0.5f;
        const float StuckSeconds = 1.5f;
        /// <summary>Getting this much closer to the goal counts as progress; jostling in place does not.</summary>
        const float ProgressStep = 0.3f;
        /// <summary>Moving faster than this share of top speed counts as driving freely.</summary>
        const float FreeSpeedShare = 0.5f;
        const float CrowdArriveRadius = 2.5f;
        /// <summary>A stuck mover asks idle friends this close in front of it to step aside...</summary>
        const float ShoveReach = 2.5f;
        /// <summary>A unit giving way passes the shove on at most this many times, then stays where it is.</summary>
        const int GiveWayTries = 3;

        NavMeshAgent agent;
        Unit self;
        /// <summary>Moving only to make room for a friend: never "close enough", it passes the shove on instead.</summary>
        bool givingWay;
        int giveWayTries;
        bool moving;
        Vector3 dest;
        float slowTime;
        float bestDist;

        public bool IsMoving => moving;
        public float StoppingRadius => ArriveRadius;

        public void Configure(UnitDef def)
        {
            agent = GetComponent<NavMeshAgent>();
            agent.speed = def.speed;
            agent.acceleration = 20f;
            agent.angularSpeed = 540f;
            agent.radius = Mathf.Max(def.size.x, def.size.z) * 0.5f;
            agent.height = Mathf.Max(1f, def.size.y * 2f);
            agent.stoppingDistance = 0.1f;
            agent.autoBraking = true;
            agent.obstacleAvoidanceType = ObstacleAvoidanceType.HighQualityObstacleAvoidance;
            agent.avoidancePriority = Random.Range(30, 71);
            if (NavMesh.SamplePosition(transform.position, out var hit, 5f, NavMesh.AllAreas))
                agent.Warp(hit.position);
        }

        public void MoveTo(Vector3 target)
        {
            if (agent == null || !agent.isOnNavMesh) return;
            dest = target;
            slowTime = 0f;
            bestDist = float.MaxValue;
            givingWay = false;
            moving = agent.SetDestination(target);
            agent.isStopped = false;
        }

        void GiveWay(Vector3 to)
        {
            MoveTo(to);
            givingWay = true;
            giveWayTries = 0;
        }

        public void Stop()
        {
            moving = false;
            if (agent != null && agent.isOnNavMesh)
            {
                agent.isStopped = true;
                agent.ResetPath();
            }
        }

        void Update()
        {
            if (!moving || agent == null || agent.pathPending) return;
            Vector3 d = dest - transform.position;
            d.y = 0f;
            float dist = d.magnitude;
            if (dist <= ArriveRadius || (!agent.hasPath && agent.remainingDistance <= ArriveRadius))
            {
                Stop();
                return;
            }
            // A unit still driving freely is not stuck, only taking a detour (around a wall the straight line grows).
            if (dist < bestDist - ProgressStep || agent.velocity.magnitude > agent.speed * FreeSpeedShare) { bestDist = dist; slowTime = 0f; }
            else slowTime += Time.deltaTime;
            if (slowTime < StuckSeconds) return;
            if (!givingWay && dist <= CrowdArriveRadius) { Stop(); return; }
            if (givingWay && ++giveWayTries > GiveWayTries) { Stop(); return; }
            // Stopped units do not give way on their own: a group that arrived first would wall off a gap or a slot.
            ShoveIdleFriends(d);
            slowTime = 0f;
            bestDist = dist;
        }

        void ShoveIdleFriends(Vector3 toDest)
        {
            if (self == null) self = GetComponent<Unit>();
            if (self == null) return;
            Vector3 ahead = agent.steeringTarget - transform.position;
            ahead.y = 0f;
            if (ahead.sqrMagnitude < 0.01f) ahead = toDest;
            ahead.Normalize();
            var side = new Vector3(ahead.z, 0f, -ahead.x);
            foreach (var u in UnitRegistry.All)
            {
                if (u == null || u == self || u.Team != self.Team || u.IsAir || u.IsBuilding) continue;
                if (!(u.Mover is GroundMover other) || other.moving || other.agent == null) continue;
                Vector3 off = u.transform.position - transform.position;
                off.y = 0f;
                if (Vector3.Dot(off, ahead) <= 0f || off.magnitude > agent.radius + other.agent.radius + ShoveReach) continue;
                float sign = Vector3.Dot(off, side) >= 0f ? 1f : -1f;
                float step = agent.radius + other.agent.radius + 1f;
                var target = u.transform.position + side * (sign * step);
                if (NavMesh.SamplePosition(target, out var hit, step, NavMesh.AllAreas)) other.GiveWay(hit.position);
            }
        }
    }
}
