using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.Tests
{
    public class RearmTests
    {
        GameObject arena;
        static readonly Vector3 PadSpot = new Vector3(-20, 0, -20);

        [SetUp]
        public void SetUp()
        {
            TeamState.ResetAll();
            arena = TestArena.Build();
            CombatRules.Table = TestData.Table;
            Builder.MapBounds = new Rect(-30, -30, 60, 60);
        }

        [TearDown]
        public void TearDown()
        {
            TestUnits.ClearAll();
            Object.Destroy(arena);
            TeamState.ResetAll();
            Time.timeScale = 1f;
        }

        static Building Airfield(Vector3 at) => BuildingFactory.Spawn(TestData.Building("airfield"), 0, at, false);
        static HeliAmmo Heli(Vector3 at) => UnitFactory.Spawn(TestData.Unit("heli"), 0, at).GetComponent<HeliAmmo>();
        static void Drain(HeliAmmo h) { while (h.Ammo > 0) h.Spend(); }

        [UnityTest]
        public IEnumerator Heli_fires_eight_then_returns_and_rearms()
        {
            Airfield(PadSpot);
            var heli = Heli(new Vector3(10, 0, -15));
            Assert.IsNotNull(heli, "heli gets ammo");
            Assert.AreEqual(8, heli.Ammo);
            for (int i = 0; i < 3; i++) UnitFactory.Spawn(TestData.Unit("tank"), 1, new Vector3(15, 0, -18 + i * 3));
            int shots = 0, shotsWhileEmpty = 0;
            heli.GetComponent<WeaponController>().Fired += t => { shots++; if (heli.State != RearmState.Ready) shotsWhileEmpty++; };
            Vector3 home = Vector3.zero;
            var heliUnit = heli.GetComponent<Unit>();
            System.Action<Unit> onDry = u => { if (u == heliUnit) home = u.transform.position; };
            HeliAmmo.RanDry += onDry;
            try
            {
            Time.timeScale = 4f;
            bool rearmed = false;
            float t = 0;
            while (t < 80f && !(rearmed && heli.State == RearmState.Ready))
            {
                if (heli.State == RearmState.Rearming) rearmed = true;
                t += Time.deltaTime;
                yield return null;
            }
            Assert.GreaterOrEqual(shots, 8);
            Assert.AreEqual(0, shotsWhileEmpty, "no shots on the way home or on the pad");
            Assert.IsTrue(rearmed, "landed and reloaded");
            Assert.AreEqual(8, heli.Ammo);
            t = 0;
            while (t < 20f && Flat(heli.transform.position, home) > 3f) { t += Time.deltaTime; yield return null; }
            Assert.LessOrEqual(Flat(heli.transform.position, home), 3f, "back where it ran dry");
            }
            finally { HeliAmmo.RanDry -= onDry; }
        }

        [UnityTest]
        public IEnumerator No_airfield_heli_holds_and_waits()
        {
            var heli = Heli(new Vector3(10, 0, -15));
            yield return null;
            Drain(heli);
            yield return null;
            Assert.AreEqual(RearmState.Waiting, heli.State);
            var start = heli.transform.position;
            yield return new WaitForSeconds(2f);
            Assert.Less(Flat(heli.transform.position, start), 1f);
            Airfield(PadSpot);
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(RearmState.Returning, heli.State);
        }

        [UnityTest]
        public IEnumerator Airfield_destroyed_on_the_way_heli_waits()
        {
            var field = Airfield(new Vector3(-24, 0, -24));
            var heli = Heli(new Vector3(24, 0, -15));
            yield return null;
            Drain(heli);
            yield return null;
            Assert.AreEqual(RearmState.Returning, heli.State);
            Object.Destroy(field.gameObject);
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(RearmState.Waiting, heli.State);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator Two_helis_rearm_on_one_airfield()
        {
            Airfield(PadSpot);
            var a = Heli(new Vector3(10, 0, -15));
            var b = Heli(new Vector3(12, 0, -12));
            yield return null;
            Drain(a);
            Drain(b);
            Time.timeScale = 4f;
            float minGap = float.MaxValue, t = 0;
            while (t < 60f && !(a.Ammo == 8 && b.Ammo == 8))
            {
                if (a.State == RearmState.Rearming && b.State == RearmState.Rearming)
                    minGap = Mathf.Min(minGap, Flat(a.transform.position, b.transform.position));
                t += Time.deltaTime;
                yield return null;
            }
            Assert.AreEqual(8, a.Ammo);
            Assert.AreEqual(8, b.Ammo);
            Assert.Less(minGap, float.MaxValue, "both sat on the pad together");
            Assert.GreaterOrEqual(minGap, 1.5f, "on separate spots");
        }

        [UnityTest]
        public IEnumerator Empty_heli_ignores_attack_order()
        {
            Airfield(PadSpot);
            var heli = Heli(new Vector3(10, 0, -15));
            var tank = UnitFactory.Spawn(TestData.Unit("tank"), 1, new Vector3(20, 0, -15));
            yield return null;
            Drain(heli);
            yield return null;
            Assert.AreEqual(RearmState.Returning, heli.State);
            CommandController.IssueAttack(new[] { heli.GetComponent<Unit>() }, tank);
            yield return null;
            Assert.AreEqual(RearmState.Returning, heli.State);
            Assert.IsNull(heli.GetComponent<WeaponController>().CommandedTarget);
        }

        [UnityTest]
        public IEnumerator Info_panel_shows_ammo()
        {
            var heli = Heli(new Vector3(10, 0, -15));
            var go = new GameObject("Game");
            var sel = go.AddComponent<SelectionController>();
            var panel = go.AddComponent<InfoPanel>();
            panel.selection = sel;
            yield return null;
            sel.Selection.Replace(new[] { heli.GetComponent<Unit>() });
            StringAssert.Contains("Ammo 8/8", panel.Describe());
            Object.Destroy(go);
        }

        [UnityTest]
        public IEnumerator Waiting_heli_takes_move_order()
        {
            var heli = Heli(new Vector3(10, 0, -15));
            yield return null;
            Drain(heli);
            yield return null;
            Assert.AreEqual(RearmState.Waiting, heli.State);
            var dest = new Vector3(-5, 0, -15);
            CommandController.IssueMove(new[] { heli.GetComponent<Unit>() }, dest);
            float t = 0;
            while (t < 8f && Flat(heli.transform.position, dest) > 2f) { t += Time.deltaTime; yield return null; }
            Assert.LessOrEqual(Flat(heli.transform.position, dest), 2f, "an empty heli with no airfield can still be moved");
        }

        [UnityTest]
        public IEnumerator Second_run_dry_returns_to_nearest_airfield()
        {
            Airfield(PadSpot);
            var heli = Heli(new Vector3(10, 0, -15));
            yield return null;
            Drain(heli);
            Time.timeScale = 4f;
            bool rearmed = false;
            float t = 0;
            while (t < 60f && !(rearmed && heli.State == RearmState.Ready))
            {
                if (heli.State == RearmState.Rearming) rearmed = true;
                t += Time.deltaTime;
                yield return null;
            }
            Assert.AreEqual(RearmState.Ready, heli.State);
            var home = new Vector3(10, 0, -15);
            t = 0;
            while (t < 30f && Flat(heli.transform.position, home) > 3f) { t += Time.deltaTime; yield return null; }
            Assert.LessOrEqual(Flat(heli.transform.position, home), 3f, "flew back home first");
            Time.timeScale = 1f;
            var near = heli.transform.position + new Vector3(8, 0, 8);
            var forward = Airfield(near);
            yield return null;
            Drain(heli);
            yield return null;
            Assert.AreEqual(RearmState.Returning, heli.State);
            float before = Flat(heli.transform.position, forward.transform.position);
            yield return new WaitForSeconds(1.5f);
            Assert.Less(Flat(heli.transform.position, forward.transform.position), before - 1f, "heads to the closer airfield");
        }

        static float Flat(Vector3 a, Vector3 b) => Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z));
    }
}
