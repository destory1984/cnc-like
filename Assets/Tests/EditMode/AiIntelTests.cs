using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    public class AiIntelTests
    {
        [Test]
        public void Intel_remembers_seen_building()
        {
            var i = new AiIntel();
            i.SawBuilding(7, new Vector3(10, 0, 10), "barracks", 1f);
            Assert.IsTrue(i.Knows(7));
            Assert.AreEqual(1, i.Count);
            i.SawBuilding(7, new Vector3(10, 0, 10), "barracks", 2f);
            Assert.AreEqual(1, i.Count, "seeing it again does not duplicate");
        }

        [Test]
        public void Intel_forgets_building_when_spot_seen_empty()
        {
            var i = new AiIntel();
            i.SawBuilding(7, new Vector3(10, 0, 10), "barracks", 1f);
            i.SpotSeenEmpty(7);
            Assert.IsFalse(i.Knows(7));
            Assert.AreEqual(0, i.Count);
        }

        [Test]
        public void Intel_target_is_nearest_known()
        {
            var i = new AiIntel();
            i.SawBuilding(1, new Vector3(100, 0, 100), "hq", 1f);
            i.SawBuilding(2, new Vector3(20, 0, 20), "power", 1f);
            Assert.IsTrue(i.TryTarget(Vector3.zero, out int id, out var pos));
            Assert.AreEqual(2, id);
            Assert.AreEqual(new Vector3(20, 0, 20), pos);
        }

        [Test]
        public void Intel_empty_has_no_target()
        {
            Assert.IsFalse(new AiIntel().TryTarget(Vector3.zero, out _, out _));
        }
    }
}
