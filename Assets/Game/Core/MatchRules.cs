namespace Game
{
    public enum MatchOutcome { Ongoing, Victory, Defeat, Draw }

    /// <summary>A side with no buildings left (construction sites count) has lost.</summary>
    public static class MatchRules
    {
        public static MatchOutcome Evaluate(int localTeam, int localBuildings, int enemyBuildings)
        {
            if (localBuildings <= 0 && enemyBuildings <= 0) return MatchOutcome.Draw;
            if (localBuildings <= 0) return MatchOutcome.Defeat;
            if (enemyBuildings <= 0) return MatchOutcome.Victory;
            return MatchOutcome.Ongoing;
        }
    }
}
