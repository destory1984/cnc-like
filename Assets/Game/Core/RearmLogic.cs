namespace Game
{
    public enum RearmState { Ready, Returning, Landing, Rearming, TakingOff, Waiting }

    /// <summary>Helicopter ammo cycle: fight, fly home, land, reload, take off.</summary>
    public static class RearmLogic
    {
        public static RearmState Next(RearmState s, int ammo, int max, bool hasPad, bool atPad, bool landed, bool airborne)
        {
            switch (s)
            {
                case RearmState.Ready: return ammo > 0 ? s : hasPad ? RearmState.Returning : RearmState.Waiting;
                case RearmState.Waiting: return hasPad ? RearmState.Returning : s;
                case RearmState.Returning: return !hasPad ? RearmState.Waiting : atPad ? RearmState.Landing : s;
                case RearmState.Landing: return !hasPad ? RearmState.TakingOff : landed ? RearmState.Rearming : s;
                case RearmState.Rearming: return !hasPad || ammo >= max ? RearmState.TakingOff : s;
                case RearmState.TakingOff: return airborne ? RearmState.Ready : s;
                default: return s;
            }
        }
    }
}
