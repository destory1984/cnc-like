using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    public class FormationPlannerTests
    {
        [Test]
        public void Formation_twenty_units_get_distinct_slots()
        {
            var slots = FormationPlanner.Slots(new Vector3(10, 0, 10), Vector3.forward, 20, 1.5f);
            Assert.AreEqual(20, slots.Count);
            for (int i = 0; i < slots.Count; i++)
                for (int j = i + 1; j < slots.Count; j++)
                    Assert.GreaterOrEqual(Vector3.Distance(slots[i], slots[j]), 1.5f - 1e-3f);
        }

        [TestCase(7)]
        [TestCase(20)]
        [TestCase(3)]
        public void Formation_centered_on_target(int count)
        {
            var center = new Vector3(-4, 0, 7);
            var slots = FormationPlanner.Slots(center, new Vector3(1, 0, 1), count, 2f);
            var mean = slots.Aggregate(Vector3.zero, (a, b) => a + b) / slots.Count;
            Assert.Less(Vector3.Distance(mean, center), 1f);
        }

        [Test]
        public void Single_unit_goes_to_center()
        {
            var slots = FormationPlanner.Slots(new Vector3(3, 0, 4), Vector3.forward, 1, 2f);
            Assert.AreEqual(new Vector3(3, 0, 4), slots[0]);
        }

        [Test]
        public void Front_row_faces_direction()
        {
            var slots = FormationPlanner.Slots(Vector3.zero, Vector3.forward, 4, 2f);
            Assert.Greater(slots[0].z, slots[3].z);
        }

        [Test]
        public void Zero_facing_does_not_produce_nan()
        {
            var slots = FormationPlanner.Slots(Vector3.zero, Vector3.zero, 4, 2f);
            Assert.IsFalse(slots.Any(s => float.IsNaN(s.x) || float.IsNaN(s.z)));
        }
    }
}
