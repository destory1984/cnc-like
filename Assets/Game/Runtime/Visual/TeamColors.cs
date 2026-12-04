using UnityEngine;

namespace Game
{
    public static class TeamColors
    {
        static readonly Color Player = new Color(0.2f, 0.45f, 1f);
        static readonly Color Enemy = new Color(1f, 0.25f, 0.2f);

        /// <summary>Team 0 = player, team 1 = AI.</summary>
        public static Color For(int team) => team == 0 ? Player : Enemy;
    }
}
