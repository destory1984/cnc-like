using System.Collections.Generic;
using UnityEngine;

namespace Game
{
    /// <summary>Per-team economy: money, power and (from Task 3) buildings.</summary>
    public partial class TeamState
    {
        static readonly Dictionary<int, TeamState> Teams = new Dictionary<int, TeamState>();

        public int Team { get; }
        public Wallet Wallet { get; } = new Wallet();
        public PowerGrid Power { get; } = new PowerGrid();

        TeamState(int team) => Team = team;

        public static TeamState Get(int team)
        {
            if (!Teams.TryGetValue(team, out var s)) Teams[team] = s = new TeamState(team);
            return s;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void ResetAll() => Teams.Clear();
    }
}
