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
        public const int MinPowerMargin = 20;
        public const int MaxPowerPlants = 6;
        public const int MaxHarvesters = 4;
        public const float ScoutStep = 16f;
        public const float SpotRingStep = 9f;
        public const int SpotRings = 5;
        public const int SpotsPerRing = 12;
        public const int QueueDepth = 2;
        public const float DefendRadius = 30f;
        public const float ThreatMemorySeconds = 60f;
        public const float RallyDistance = 14f;
        public const float DroneStrikeRange = 25f;
    }
}
