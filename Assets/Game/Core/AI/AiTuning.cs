namespace Game
{
    /// <summary>Every number that sets how the computer opponent plays. Tune here; logic stays put.</summary>
    public static class AiTuning
    {
        public const float TickSeconds = 1f;
        /// <summary>No attack before 6 minutes, so a first-time player has time to set up.</summary>
        public const float FirstAttackTime = 360f;
        public const int FirstWave = 8;
        public const int WaveGrowth = 3;
        /// <summary>Waves stop growing here: the AI economy keeps 11-14 units, so a higher bar leaves a winning army at home.</summary>
        public const int MaxWave = 11;
        /// <summary>An army that has not grown for this long goes with what it has (both economies can run dry).</summary>
        public const float StallAttackSeconds = 180f;
        public const int MinRaid = 4;
        public const int MinPowerMargin = 20;
        public const int MaxPowerPlants = 6;
        public const int MaxHarvesters = 4;
        /// <summary>At or below this many harvesters (alive or queued) the AI keeps the price of one more.</summary>
        public const int MinHarvesters = 1;
        public const int MaxDrones = 2; // alive + queued; one scouts, one strikes
        public const float ScoutStep = 16f;
        public const float SpotRingStep = 9f;
        public const int SpotRings = 5;
        public const int SpotsPerRing = 12;
        public const int QueueDepth = 2;
        public const float DefendRadius = 30f;
        /// <summary>Enemies this close to any own building or harvester are fought as raiders.</summary>
        public const float GuardRadius = 15f;
        /// <summary>Defenders give up a raider that gets this much farther than the guarded area.</summary>
        public const float LeashMargin = 15f;
        public const float ThreatMemorySeconds = 60f;
        public const float RallyDistance = 14f;
        public const float DroneStrikeRange = 25f;
    }
}
