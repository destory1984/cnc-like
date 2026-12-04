using NUnit.Framework;

namespace Game.Tests
{
    public class HarvesterLogicTests
    {
        static HarvestState Next(HarvestState s, float load, bool hasField, bool atField, bool hasRef, bool atRef, bool unloadDone = false) =>
            HarvesterLogic.Next(s, load, 200, hasField, atField, hasRef, atRef, unloadDone);

        [Test] public void Full_load_goes_to_refinery() =>
            Assert.AreEqual(HarvestState.ToRefinery, Next(HarvestState.Mining, 200, true, true, true, false));

        [Test] public void No_refinery_waits_with_load() =>
            Assert.AreEqual(HarvestState.Waiting, Next(HarvestState.Mining, 200, true, true, false, false));

        [Test] public void Empty_fields_with_load_returns_to_refinery() =>
            Assert.AreEqual(HarvestState.ToRefinery, Next(HarvestState.Mining, 50, false, false, true, false));

        [Test] public void Nothing_to_do_is_idle() =>
            Assert.AreEqual(HarvestState.Idle, Next(HarvestState.Idle, 0, false, false, true, false));

        [Test] public void Arriving_at_field_starts_mining() =>
            Assert.AreEqual(HarvestState.Mining, Next(HarvestState.ToField, 0, true, true, true, false));

        [Test] public void Arriving_at_refinery_unloads() =>
            Assert.AreEqual(HarvestState.Unloading, Next(HarvestState.ToRefinery, 200, true, false, true, true));

        [Test] public void Unload_done_heads_back_to_field() =>
            Assert.AreEqual(HarvestState.ToField, Next(HarvestState.Unloading, 0, true, false, true, true, unloadDone: true));

        [Test] public void Waiting_resumes_when_refinery_appears() =>
            Assert.AreEqual(HarvestState.ToRefinery, Next(HarvestState.Waiting, 200, true, false, true, false));

        [Test] public void Refinery_lost_while_unloading_waits() =>
            Assert.AreEqual(HarvestState.Waiting, Next(HarvestState.Unloading, 200, true, false, false, false));
    }
}
