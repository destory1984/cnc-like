using NUnit.Framework;

namespace Game.Tests
{
    public class RearmLogicTests
    {
        static RearmState N(RearmState s, int ammo = 0, bool pad = true, bool atPad = false, bool landed = false, bool airborne = false) =>
            RearmLogic.Next(s, ammo, 8, pad, atPad, landed, airborne);

        [Test] public void Ready_stays_ready_with_ammo() => Assert.AreEqual(RearmState.Ready, N(RearmState.Ready, ammo: 3));
        [Test] public void Ready_empty_returns() => Assert.AreEqual(RearmState.Returning, N(RearmState.Ready));
        [Test] public void Ready_empty_without_pad_waits() => Assert.AreEqual(RearmState.Waiting, N(RearmState.Ready, pad: false));
        [Test] public void Waiting_goes_when_pad_appears() => Assert.AreEqual(RearmState.Returning, N(RearmState.Waiting));
        [Test] public void Waiting_holds_without_pad() => Assert.AreEqual(RearmState.Waiting, N(RearmState.Waiting, pad: false));
        [Test] public void Returning_loses_pad_waits() => Assert.AreEqual(RearmState.Waiting, N(RearmState.Returning, pad: false));
        [Test] public void Returning_at_pad_lands() => Assert.AreEqual(RearmState.Landing, N(RearmState.Returning, atPad: true));
        [Test] public void Landing_touches_down() => Assert.AreEqual(RearmState.Rearming, N(RearmState.Landing, atPad: true, landed: true));
        [Test] public void Landing_loses_pad_takes_off() => Assert.AreEqual(RearmState.TakingOff, N(RearmState.Landing, pad: false));
        [Test] public void Rearming_full_takes_off() => Assert.AreEqual(RearmState.TakingOff, N(RearmState.Rearming, ammo: 8, landed: true));
        [Test] public void Rearming_partial_stays() => Assert.AreEqual(RearmState.Rearming, N(RearmState.Rearming, ammo: 4, landed: true));
        [Test] public void Rearming_loses_pad_takes_off() => Assert.AreEqual(RearmState.TakingOff, N(RearmState.Rearming, ammo: 4, pad: false));
        [Test] public void TakingOff_airborne_ready() => Assert.AreEqual(RearmState.Ready, N(RearmState.TakingOff, ammo: 8, airborne: true));
        [Test] public void TakingOff_still_climbing() => Assert.AreEqual(RearmState.TakingOff, N(RearmState.TakingOff, ammo: 8));
    }
}
