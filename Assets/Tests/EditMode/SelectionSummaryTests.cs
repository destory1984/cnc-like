using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    public class SelectionSummaryTests
    {
        static UnitDef D(string id, string name)
        {
            var d = ScriptableObject.CreateInstance<UnitDef>();
            d.id = id; d.displayName = name;
            return d;
        }

        [Test]
        public void Group_counts_and_orders()
        {
            var tank = D("tank", "Main Battle Tank");
            var rifle = D("rifle", "Rifle Infantry");
            var g = SelectionSummary.Group(new[] { tank, rifle, tank, null });
            Assert.AreEqual(2, g.Count);
            Assert.AreSame(tank, g[0].def);
            Assert.AreEqual(2, g[0].count);
            Assert.AreSame(rifle, g[1].def);
            Assert.AreEqual(1, g[1].count);
        }

        [Test]
        public void Group_ties_by_name()
        {
            var rifle = D("rifle", "Rifle Infantry");
            var aa = D("aa", "AA Vehicle");
            var g = SelectionSummary.Group(new[] { rifle, aa });
            Assert.AreSame(aa, g[0].def);
        }

        [Test]
        public void Empty_gives_empty() => Assert.AreEqual(0, SelectionSummary.Group(new UnitDef[0]).Count);
    }
}
