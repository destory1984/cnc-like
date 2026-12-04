using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.Tests
{
    public class InfoPanelTests
    {
        GameObject arena, game;
        SelectionController sel;
        InfoPanel panel;

        [SetUp]
        public void SetUp()
        {
            arena = TestArena.Build();
            game = new GameObject("Game");
            sel = game.AddComponent<SelectionController>();
            panel = game.AddComponent<InfoPanel>();
            panel.selection = sel;
        }

        [TearDown]
        public void TearDown()
        {
            TestUnits.ClearAll();
            Object.Destroy(game);
            Object.Destroy(arena);
        }

        [UnityTest]
        public IEnumerator Describes_single_and_group()
        {
            var rifle = UnitFactory.Spawn(TestData.Unit("rifle"), 0, new Vector3(-10, 0, -10));
            var t1 = UnitFactory.Spawn(TestData.Unit("tank"), 0, new Vector3(-5, 0, -10));
            var t2 = UnitFactory.Spawn(TestData.Unit("tank"), 0, new Vector3(0, 0, -10));
            yield return null;
            Assert.AreEqual("", panel.Describe());
            sel.Selection.Replace(new[] { rifle });
            StringAssert.Contains("Rifle Infantry", panel.Describe());
            StringAssert.Contains("100/100", panel.Describe());
            sel.Selection.Add(new[] { t1, t2 });
            StringAssert.Contains("Main Battle Tank x2", panel.Describe());
            StringAssert.Contains("Rifle Infantry x1", panel.Describe());
        }

        [UnityTest]
        public IEnumerator Select_only_keeps_one_type()
        {
            var rifle = UnitFactory.Spawn(TestData.Unit("rifle"), 0, new Vector3(-10, 0, -10));
            var tank = UnitFactory.Spawn(TestData.Unit("tank"), 0, new Vector3(-5, 0, -10));
            yield return null;
            sel.Selection.Replace(new[] { rifle, tank });
            sel.SelectOnly(u => u.Def == tank.Def);
            Assert.AreEqual(1, sel.Selection.Items.Count);
            Assert.AreSame(tank, sel.Selection.Items[0]);
        }

        [UnityTest]
        public IEnumerator Harvester_shows_its_load()
        {
            var truck = UnitFactory.Spawn(TestData.Unit("harvester"), 0, new Vector3(-10, 0, -10));
            yield return null;
            sel.Selection.Replace(new[] { truck });
            StringAssert.Contains("Load 0/200", panel.Describe());
        }
    }
}
