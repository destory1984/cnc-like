using UnityEngine;

namespace Game
{
    /// <summary>When a stuck ground unit may call its spot close enough.</summary>
    public static class MoveRules
    {
        /// <summary>Close enough with no help needed.</summary>
        public const float SettleRadius = 2.5f;

        /// <summary>Each shove that did not free the unit widens the radius by this much...</summary>
        public const float SettleGrowth = 1f;
        /// <summary>...up to this, so a unit never settles far from where it was sent.</summary>
        public const float SettleMax = 6f;

        /// <summary>A unit giving way never ends further than this from the spot it was sent to.</summary>
        public const float MaxGiveWayDrift = 5f;

        public static bool ShouldSettle(float distToGoal, int failedShoves) =>
            distToGoal <= Mathf.Min(SettleRadius + failedShoves * SettleGrowth, SettleMax);
    }
}
