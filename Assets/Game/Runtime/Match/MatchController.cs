using System;
using UnityEngine;

namespace Game
{
    /// <summary>Counters shown on the end screen, per team.</summary>
    public class MatchStats
    {
        public readonly int[] Built = new int[2];
        public readonly int[] Lost = new int[2];
        public readonly int[] BuildingsLost = new int[2];
    }

    /// <summary>
    /// Ends the match when a side has no buildings left: stops the AI, blocks battlefield input
    /// and slows the battle to a standstill behind the result.
    /// </summary>
    public class MatchController : MonoBehaviour
    {
        public const float CheckSeconds = 0.5f;
        public const float GraceSeconds = 2f;
        public const float SlowSeconds = 1.5f;

        public int localTeam = 0;
        public int enemyTeam = 1;

        public static MatchController Active { get; private set; }
        public static event Action<MatchOutcome> Ended;

        public MatchOutcome Outcome { get; private set; } = MatchOutcome.Ongoing;
        /// <summary>Seconds of battle (game time) until the end.</summary>
        public float Elapsed { get; private set; }
        public MatchStats Stats { get; } = new MatchStats();

        float checkLeft;
        float startUnscaled;
        float endedUnscaled = -1f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Active = null;
            Ended = null;
        }

        void OnEnable()
        {
            Active = this;
            startUnscaled = Time.unscaledTime;
            Producer.Produced += OnProduced;
            Unit.AnyDied += OnDied;
        }

        void OnDisable()
        {
            Producer.Produced -= OnProduced;
            Unit.AnyDied -= OnDied;
            if (Active == this) Active = null;
            RestoreIfEnded();
        }

        void OnDestroy() => RestoreIfEnded();

        /// <summary>A referee that stops (disabled or destroyed) never leaves the game frozen or with input blocked.</summary>
        void RestoreIfEnded()
        {
            if (endedUnscaled < 0f) return;
            Time.timeScale = 1f;
            InputGate.MatchOver = false;
        }

        void OnProduced(Unit u)
        {
            if (Outcome == MatchOutcome.Ongoing && u != null && u.Team >= 0 && u.Team < 2) Stats.Built[u.Team]++;
        }

        void OnDied(Unit u)
        {
            if (Outcome != MatchOutcome.Ongoing || u == null || u.Team < 0 || u.Team > 1) return;
            if (u.IsBuilding) Stats.BuildingsLost[u.Team]++;
            else Stats.Lost[u.Team]++;
        }

        void Update()
        {
            if (Outcome != MatchOutcome.Ongoing)
            {
                float k = Mathf.Clamp01((Time.unscaledTime - endedUnscaled) / SlowSeconds);
                Time.timeScale = 1f - k;
                return;
            }
            Elapsed += Time.deltaTime;
            if (Time.unscaledTime - startUnscaled < GraceSeconds) return;
            checkLeft -= Time.unscaledDeltaTime;
            if (checkLeft > 0f) return;
            checkLeft = CheckSeconds;
            Check();
        }

        public void Check()
        {
            if (Outcome != MatchOutcome.Ongoing) return;
            var result = MatchRules.Evaluate(localTeam, Count(localTeam), Count(enemyTeam));
            if (result == MatchOutcome.Ongoing) return;
            Outcome = result;
            endedUnscaled = Time.unscaledTime;
            InputGate.MatchOver = true;
            foreach (var ai in FindObjectsByType<AiController>(FindObjectsSortMode.None)) ai.enabled = false;
            Ended?.Invoke(result);
        }

        internal static int Count(int team)
        {
            int n = 0;
            foreach (var b in TeamState.Get(team).Buildings)
                if (b != null && b.Unit != null && !b.Unit.Health.IsDead) n++;
            return n;
        }
    }
}
