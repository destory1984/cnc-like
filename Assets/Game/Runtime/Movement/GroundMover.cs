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
        const float StuckSpeed = 0.2f;
        const float CrowdArriveRadius = 2.5f;

        NavMeshAgent agent;
        bool moving;
        Vector3 dest;
        float slowTime;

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
            moving = agent.SetDestination(target);
            agent.isStopped = false;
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
            slowTime = agent.velocity.magnitude < StuckSpeed ? slowTime + Time.deltaTime : 0f;
            if (slowTime >= StuckSeconds && dist <= CrowdArriveRadius) Stop();
        }
    }
}
