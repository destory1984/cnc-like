using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.Tests
{
    public class MovementTests
    {
        GameObject arena;

        [SetUp] public void SetUp() => arena = TestArena.Build();

        [TearDown]
        public void TearDown()
        {
            TestUnits.ClearAll();
            Object.Destroy(arena);
        }

        [UnityTest]
        public IEnumerator Ground_unit_reaches_destination()
        {
            var u = UnitFactory.Spawn(TestUnits.Def(speed: 4f), 0, new Vector3(0, 0, -15));
            yield return null;
            var dest = new Vector3(5, 0, 15);
            u.Mover.MoveTo(dest);
            float t = 0;
            while (t < 10f && u.Mover.IsMoving) { t += Time.deltaTime; yield return null; }
            Assert.Less(Flat(u.transform.position - dest), 1.0f);
        }

        [UnityTest]
        public IEnumerator Twenty_units_pass_choke_and_arrive()
        {
            Time.timeScale = 2f;
            try
            {
                var def = TestUnits.Def(speed: 3.5f);
                var units = new List<Unit>();
                for (int i = 0; i < 20; i++)
                    units.Add(UnitFactory.Spawn(def, 0, new Vector3(-6 + (i % 5) * 2.5f, 0, -15 - (i / 5) * 2.5f)));
                yield return null;
                var dest = new Vector3(0, 0, 15);
                CommandController.IssueMove(units, dest);
                float t = 0;
                while (t < 25f && units.Any(u => u.Mover.IsMoving)) { t += Time.deltaTime; yield return null; }
                Assert.IsFalse(units.Any(u => u.Mover.IsMoving), $"still moving after {t:0.0}s");
                foreach (var u in units) Assert.Less(Flat(u.transform.position - dest), 6f, u.name);
            }
            finally { Time.timeScale = 1f; }
        }

        [UnityTest]
        public IEnumerator Air_unit_flies_over_wall_at_fly_height()
        {
            var def = TestUnits.Def(air: true, speed: 9f);
            var u = UnitFactory.Spawn(def, 0, new Vector3(20, 0, -15));
            yield return null;
            var dest = new Vector3(20, 0, 15);
            u.Mover.MoveTo(dest);
            float t = 0;
            bool checkedMid = false;
            while (t < 10f && u.Mover.IsMoving)
            {
                if (Mathf.Abs(u.transform.position.z) < 2f)
                {
                    Assert.AreEqual(def.flyHeight, u.transform.position.y, 0.5f);
                    checkedMid = true;
                }
                t += Time.deltaTime;
                yield return null;
            }
            Assert.IsTrue(checkedMid, "crossed the wall line");
            Assert.Less(Flat(u.transform.position - dest), 1.0f);
        }

        static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;
    }
}
