#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Game.Tests
{
    /// <summary>Spec failure condition: a group moved at once must not jam in a chokepoint. Real map, real unit bodies.</summary>
    public class ChokepointTests
    {
        const string ScenePath = "Assets/Game/Scenes/Skirmish.unity";
        const float Speed = 4f;

        [UnityTearDown] public IEnumerator TearDown() => TestScenes.UnloadIfActive(ScenePath);

        static IEnumerator Load()
        {
            var op = EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            while (!op.isDone) yield return null;
            yield return null;
            TestArena.ClearLeftovers();
        }

        /// <summary>A block of units, 5 per row, 3 m apart, rows stepping away from the gap by <paramref name="rowStep"/>.</summary>
        static List<Unit> Block(string[] ids, Vector3 front, float rowStep)
        {
            var list = new List<Unit>();
            for (int i = 0; i < ids.Length; i++)
            {
                var pos = front + new Vector3(((i % 5) - 2) * 3f, 0, (i / 5) * rowStep);
                list.Add(UnitFactory.Spawn(TestData.Unit(ids[i]), 0, pos));
            }
            return list;
        }

        static string[] Ids(params (string id, int n)[] parts) => parts.SelectMany(p => Enumerable.Repeat(p.id, p.n)).ToArray();

        /// <summary>Runs until every group has stopped or the time is up, then asserts each unit stopped within
        /// <paramref name="arrive"/> of its group's goal (the formation's corner slot plus a little).</summary>
        static IEnumerator Run(float seconds, float arrive, params (List<Unit> units, Vector3 dest)[] groups)
        {
            yield return null;
            foreach (var g in groups) CommandController.IssueMove(g.units, g.dest);
            float t = 0f;
            Time.timeScale = Speed;
            try
            {
                while (t < seconds && groups.Any(g => g.units.Any(u => u.Mover.IsMoving)))
                {
                    t += Time.deltaTime;
                    yield return null;
                }
            }
            finally { Time.timeScale = 1f; }
            bool bad = groups.Any(g => g.units.Any(u =>
            {
                var off = u.transform.position - g.dest; off.y = 0f;
                return u.Mover.IsMoving || off.magnitude >= arrive;
            }));
            if (bad) Debug.Log($"[jam] {TestContext.CurrentContext.Test.Name} after {t:0.0}s\n" + Dump(groups));
            foreach (var g in groups)
                foreach (var u in g.units)
                {
                    var d = u.transform.position - g.dest; d.y = 0f;
                    var ag = u.GetComponent<UnityEngine.AI.NavMeshAgent>();
                    Assert.IsFalse(u.Mover.IsMoving, $"{u.Def.id} still moving after {t:0.0}s at {u.transform.position} " +
                        $"(heading to {ag.destination}, path {ag.pathStatus}, {ag.remainingDistance:0.0} m left, speed {ag.velocity.magnitude:0.00})");
                    Assert.Less(d.magnitude, arrive, $"{u.Def.id} stopped {d.magnitude:0.0} m from its goal at {u.transform.position} after {t:0.0}s");
                }
        }

        /// <summary>Every unit's group, kind, position, speed and goal: what a jam looked like when the clock ran out.</summary>
        static string Dump((List<Unit> units, Vector3 dest)[] groups)
        {
            var sb = new System.Text.StringBuilder();
            for (int gi = 0; gi < groups.Length; gi++)
                foreach (var u in groups[gi].units)
                {
                    var ag = u.GetComponent<UnityEngine.AI.NavMeshAgent>();
                    sb.Append($"g{gi} {u.Def.id} pos {u.transform.position} moving {u.Mover.IsMoving} vel {ag.velocity.magnitude:0.00} " +
                        $"to {ag.destination} prio {ag.avoidancePriority}").AppendLine();
                }
            return sb.ToString();
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator Mixed_army_passes_a_real_gap()
        {
            yield return Load();
            var army = Block(Ids(("rifle", 10), ("tank", 6), ("at_inf", 4)), new Vector3(60, 0, 85), -3.5f);
            // 20 units: 5x4 slots about 4.5 m apart, the corner slot is ~11 m from the centre,
            // and a unit that gave way to a friend stays about 4 m off its slot.
            yield return Run(60f, 16f, (army, new Vector3(60, 0, 125)));
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator Two_groups_cross_a_gap_head_on()
        {
            yield return Load();
            var north = Ids(("rifle", 6), ("tank", 6));
            var south = Block(north, new Vector3(60, 0, 88), -3.5f);
            var fromNorth = Block(north, new Vector3(60, 0, 112), 3.5f);
            // 12 units: 4x3 slots, corner ~8 m out, plus a give-way step.
            yield return Run(75f, 13f, (south, new Vector3(60, 0, 125)), (fromNorth, new Vector3(60, 0, 75)));
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator Harvester_and_tanks_share_a_gap()
        {
            yield return Load();
            var group = Block(Ids(("harvester", 2), ("tank", 4)), new Vector3(140, 0, 88), -4f);
            yield return Run(60f, 10f, (group, new Vector3(140, 0, 125)));
        }
    }
}
#endif
