namespace Game
{
    public enum HarvestState { Idle, ToField, Mining, ToRefinery, Unloading, Waiting }

    /// <summary>Decides a harvester's next state from what it can see this frame.</summary>
    public static class HarvesterLogic
    {
        public static HarvestState Next(HarvestState s, float load, int capacity, bool hasField, bool atField,
            bool hasRefinery, bool atRefinery, bool unloadDone)
        {
            bool full = load >= capacity;
            HarvestState Deliver() => hasRefinery ? HarvestState.ToRefinery : HarvestState.Waiting;

            switch (s)
            {
                case HarvestState.Waiting:
                    return hasRefinery ? HarvestState.ToRefinery : HarvestState.Waiting;
                case HarvestState.ToRefinery:
                    if (!hasRefinery) return HarvestState.Waiting;
                    return atRefinery ? HarvestState.Unloading : HarvestState.ToRefinery;
                case HarvestState.Unloading:
                    if (!hasRefinery) return HarvestState.Waiting;
                    if (!unloadDone) return HarvestState.Unloading;
                    return hasField ? HarvestState.ToField : HarvestState.Idle;
                case HarvestState.Mining:
                case HarvestState.ToField:
                    if (full) return Deliver();
                    if (!hasField) return load > 0f ? Deliver() : HarvestState.Idle;
                    return atField ? HarvestState.Mining : HarvestState.ToField;
                default: // Idle
                    if (full || (!hasField && load > 0f)) return Deliver();
                    return hasField ? HarvestState.ToField : HarvestState.Idle;
            }
        }
    }
}
