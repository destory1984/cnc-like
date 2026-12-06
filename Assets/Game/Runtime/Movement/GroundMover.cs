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
        /// <summary>A stuck mover asks idle friends this close in front of it to step aside...</summary>
        const float ShoveReach = 2.5f;
        /// <summary>A unit giving way passes the shove on at most this many times, then stays where it is.</summary>
        const int GiveWayTries = 3;
        /// <summary>An idle unit pushed off its spot walks back after standing this long.</summary>
        const float ReturnDelay = 2f;
        /// <summary>Blocked walks back before an idle unit accepts where it stands as its spot.</summary>
        const int ReturnTries = 3;

        NavMeshAgent agent;
        Unit self;
        /// <summary>Moving only to make room for a friend: never "close enough", it passes the shove on instead.</summary>
        bool givingWay;
        int giveWayTries;
        bool moving;
        Vector3 dest;
        float slowTime;
        float bestDist;
        /// <summary>Shoves this order made that left the unit still stuck: each one lets it settle a little further out.</summary>
        int failedShoves;
        /// <summary>Where this unit belongs when idle: where it settled after its last order, or where it was told to stop.</summary>
        Vector3 spot;
        /// <summary>Walking back to <see cref="spot"/>, not following an order: arriving does not move the spot.</summary>
        bool returning;
        float idleTime;
        int returnFails;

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
            spot = transform.position;
        }

        public void MoveTo(Vector3 target)
        {
            returnFails = 0;
            Go(target);
        }

        void Go(Vector3 target)
        {
            if (agent == null || !agent.isOnNavMesh) return;
            returning = false;
            idleTime = 0f;
            dest = target;
            slowTime = 0f;
            bestDist = float.MaxValue;
            failedShoves = 0;
            givingWay = false;
            moving = agent.SetDestination(target);
            agent.isStopped = false;
        }

        bool TryGiveWay(Vector3 target, float step)
        {
            if (!NavMesh.SamplePosition(target, out var hit, step, NavMesh.AllAreas)) return false;
            Vector3 off = hit.position - spot;
            off.y = 0f;
            if (off.magnitude > MoveRules.MaxGiveWayDrift) return false;
            GiveWay(hit.position);
            return true;
        }

        void GiveWay(Vector3 to)
        {
            Go(to);
            givingWay = true;
            giveWayTries = 0;
        }

        /// <summary>An order to stop: this unit now belongs here.</summary>
        public void Stop()
        {
            returnFails = 0;
            Halt();
            spot = transform.position;
        }

        /// <summary>The order is done (or given up): the spot is the place it settled, unless it was only making room.</summary>
        void Finish()
        {
            if (!givingWay && !returning) spot = transform.position;
            if (returning)
            {
                returnFails = 0;
                // Ended short of the spot (built over, or walled off): this is as close as it gets.
                Vector3 off = transform.position - spot;
                off.y = 0f;
                if (off.magnitude > MoveRules.MaxGiveWayDrift) spot = transform.position;
            }
            Halt();
        }

        void Halt()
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
            if (agent == null) return;
            if (!moving) { DriftBack(); return; }
            if (agent.pathPending) return;
            Vector3 d = dest - transform.position;
            d.y = 0f;
            float dist = d.magnitude;
            if (dist <= ArriveRadius || (!agent.hasPath && agent.remainingDistance <= ArriveRadius))
            {
                Finish();
                return;
            }
            // A unit still driving freely is not stuck, only taking a detour (around a wall the straight line grows).
            if (dist < bestDist - ProgressStep || MoveRules.DrivingFreely(dist, agent.velocity.magnitude, agent.speed)) { bestDist = dist; slowTime = 0f; }
            else slowTime += Time.deltaTime;
            if (slowTime < StuckSeconds) return;
            // Walking back may shove like any move, but only a few times: two units walking back into each other's
            // way must not shove each other forever. After that it takes where it stands as its spot.
            if (returning && ++returnFails > ReturnTries)
            {
                spot = transform.position;
                returnFails = 0;
                returning = false;
                Halt();
                return;
            }
            if (!givingWay && MoveRules.ShouldSettle(dist, failedShoves)) { Finish(); return; }
            if (givingWay && ++giveWayTries > GiveWayTries) { Finish(); return; }
            // Stopped units do not give way on their own: a group that arrived first would wall off a gap or a slot.
            ShoveIdleFriends(d);
            failedShoves++;
            slowTime = 0f;
            bestDist = dist;
        }

        /// <summary>Pushed off its spot by passing friends (avoidance or shoves): walk back once things calm down.</summary>
        void DriftBack()
        {
            if (!agent.isOnNavMesh) return;
            Vector3 off = transform.position - spot;
            off.y = 0f;
            if (off.magnitude <= MoveRules.MaxGiveWayDrift) { idleTime = 0f; return; }
            idleTime += Time.deltaTime;
            if (idleTime < ReturnDelay) return;
            int fails = returnFails;
            Go(spot);
            returning = true;
            returnFails = fails;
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
                // Away from the mover's line first; the other side if that would take the friend too far from its spot.
                if (!other.TryGiveWay(u.transform.position + side * (sign * step), step))
                    other.TryGiveWay(u.transform.position - side * (sign * step), step);
            }
        }
    }
}
