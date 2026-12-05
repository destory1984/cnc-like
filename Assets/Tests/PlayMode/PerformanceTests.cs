#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.Tests
{
    public class PerformanceTests
    {
        const float Budget = 1f / 60f;
        GameObject floor, fogGo;

        [TearDown]
        public void TearDown()
        {
            TestUnits.ClearAll();
            if (floor != null) Object.Destroy(floor);
            if (fogGo != null) Object.Destroy(fogGo);
            if (ImpactEffects.Instance != null) Object.Destroy(ImpactEffects.Instance.gameObject);
            TeamState.ResetAll();
            Visibility.Current = new AlwaysVisible();
            Time.timeScale = 1f;
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator Three_hundred_units_hold_sixty_fps()
        {
            TeamState.ResetAll();
            TestArena.ClearLeftovers();
            CombatRules.Table = TestData.Table;
            Builder.MapBounds = new Rect(-100, -100, 200, 200);

            floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "PerfFloor";
            floor.transform.position = new Vector3(0, -0.5f, 0);
            floor.transform.localScale = new Vector3(200, 1, 200);
            var surface = floor.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.All;
            surface.useGeometry = UnityEngine.AI.NavMeshCollectGeometry.PhysicsColliders;
            surface.BuildNavMesh();

            fogGo = new GameObject("Fog");
            fogGo.AddComponent<FogOfWar>().Map = new Rect(-100, -100, 200, 200);
            fogGo.AddComponent<FogPresenter>();
            new GameObject("FX").AddComponent<ImpactEffects>();

            string[] mix = { "rifle", "rifle", "at_inf", "tank", "aa", "arty" };
            var sides = new[] { new List<Unit>(), new List<Unit>() };
            for (int team = 0; team < 2; team++)
                for (int i = 0; i < 150; i++)
                {
                    float x = -60f + (i % 25) * 5f;
                    float z = (team == 0 ? -14f : 14f) + (i / 25) * (team == 0 ? -4f : 4f);
                    sides[team].Add(UnitFactory.Spawn(TestData.Unit(mix[i % mix.Length]), team, new Vector3(x, 0, z)));
                }
            yield return null;
            CommandController.IssueMove(sides[0], new Vector3(0, 0, 30));
            CommandController.IssueMove(sides[1], new Vector3(0, 0, -30));

            float warm = 0f;
            while (warm < 3f) { warm += Time.unscaledDeltaTime; yield return null; }

            var frames = new List<float>();
            long alloc = 0;
            float measured = 0f;
            using (var gc = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Memory, "GC Allocated In Frame"))
            {
                while (measured < 10f)
                {
                    yield return null;
                    frames.Add(Time.unscaledDeltaTime);
                    measured += Time.unscaledDeltaTime;
                    if (gc.Valid) alloc += gc.LastValue;
                }
            }

            float avg = frames.Average();
            var sorted = frames.OrderBy(f => f).ToList();
            float p95 = sorted[Mathf.Clamp(Mathf.CeilToInt(sorted.Count * 0.95f) - 1, 0, sorted.Count - 1)];
            int alive = UnitRegistry.All.Count(u => u != null && !u.Health.IsDead);
            string json = "{\n" +
                $"  \"units_at_start\": 300,\n  \"units_alive_at_end\": {alive},\n  \"frames\": {frames.Count},\n" +
                $"  \"avg_ms\": {avg * 1000f:F2},\n  \"p95_ms\": {p95 * 1000f:F2},\n" +
                $"  \"gc_bytes_per_frame\": {alloc / Mathf.Max(1, frames.Count)},\n" +
                "  \"note\": \"batch mode: simulation, scripts and effects; GPU drawing is not measured\"\n}\n";
            string path = Path.Combine(Application.dataPath, "..", "TestResults", "perf-300.json");
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, json);
            Debug.Log("perf-300: " + json);
            Assert.LessOrEqual(avg, Budget, $"average frame {avg * 1000f:F2} ms over the 16.67 ms budget");
        }
    }
}
#endif
