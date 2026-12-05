#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Game.Tests
{
    public class MapFairnessTests
    {
        const string ScenePath = "Assets/Game/Scenes/Skirmish.unity";

        [UnityTearDown] public IEnumerator TearDown() => TestScenes.UnloadIfActive(ScenePath);

        static IEnumerator Load()
        {
            var op = EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            while (!op.isDone) yield return null;
            yield return null;
        }

        static Vector3 Mirror(Vector3 p) => new Vector3(200f - p.x, p.y, 200f - p.z);

        [UnityTest]
        public IEnumerator Map_is_point_mirrored()
        {
            yield return Load();
            var blocks = Object.FindObjectsByType<BoxCollider>(FindObjectsSortMode.None)
                .Where(c => c.name.StartsWith("Rock") || c.name.StartsWith("Ridge")).ToList();
            Assert.Greater(blocks.Count(c => c.name.StartsWith("Rock")), 0, "the map has rocks");
            foreach (var b in blocks)
            {
                var want = Mirror(b.bounds.center);
                bool paired = blocks.Any(o => Vector3.Distance(o.bounds.center, want) < 0.1f
                                              && Vector3.Distance(o.bounds.size, b.bounds.size) < 0.1f);
                Assert.IsTrue(paired, $"{b.name} at {b.bounds.center} has no mirror at {want}");
            }
            foreach (var c in SkirmishSetup.ClusterCenters)
                Assert.IsTrue(SkirmishSetup.ClusterCenters.Any(o => Vector3.Distance(o, Mirror(c)) < 0.1f), $"cluster {c} is mirrored");
        }

        static float PathLength(Vector3 from, Vector3 to)
        {
            NavMesh.SamplePosition(from, out var a, 8f, NavMesh.AllAreas);
            NavMesh.SamplePosition(to, out var b, 8f, NavMesh.AllAreas);
            var path = new NavMeshPath();
            Assert.IsTrue(NavMesh.CalculatePath(a.position, b.position, NavMesh.AllAreas, path), $"path {from} -> {to}");
            Assert.AreEqual(NavMeshPathStatus.PathComplete, path.status, $"complete path {from} -> {to}");
            float len = 0f;
            for (int i = 1; i < path.corners.Length; i++) len += Vector3.Distance(path.corners[i - 1], path.corners[i]);
            return len;
        }

        static Vector3 Edge(Vector3 cluster, Vector3 from) => cluster + (from - cluster).normalized * 7f;

        [UnityTest]
        public IEnumerator Bases_reach_each_other_and_their_minerals()
        {
            yield return Load();
            var setup = Object.FindAnyObjectByType<SkirmishSetup>();
            // Next to each HQ, outside its footprint.
            var b0 = setup.team0Base + new Vector3(6, 0, 6);
            var b1 = setup.team1Base - new Vector3(6, 0, 6);
            float there = PathLength(b0, b1);
            float back = PathLength(b1, b0);
            Assert.Less(Mathf.Abs(there - back) / Mathf.Max(there, back), 0.05f, $"there {there:F1} back {back:F1}");
            var c = SkirmishSetup.ClusterCenters;
            // Measured to the cluster's edge on the base side: its centre sits among the fields,
            // where the nearest NavMesh point depends on voxel alignment rather than on the map.
            float m0 = PathLength(b0, Edge(c[0], b0)) + PathLength(b0, Edge(c[1], b0));
            float m1 = PathLength(b1, Edge(c[2], b1)) + PathLength(b1, Edge(c[3], b1));
            Assert.Less(Mathf.Abs(m0 - m1) / Mathf.Max(m0, m1), 0.05f, $"to own minerals {m0:F1} vs {m1:F1}");
            // The contested field on the far side of the ridge, measured from each base.
            float f0 = PathLength(b0, Edge(c[5], b0));
            float f1 = PathLength(b1, Edge(c[4], b1));
            Assert.Less(Mathf.Abs(f0 - f1) / Mathf.Max(f0, f1), 0.05f, $"to the far contested field {f0:F1} vs {f1:F1}");
        }
    }
}
#endif
