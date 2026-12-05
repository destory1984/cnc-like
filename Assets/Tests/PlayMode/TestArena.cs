using Unity.AI.Navigation;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>60x60 floor with a wall across z = 0 and a 6-wide gap at x = 0, NavMesh baked.</summary>
    public static class TestArena
    {
        /// <summary>Turns off systems a scene loaded by an earlier test may have left running.</summary>
        public static void ClearLeftovers()
        {
            // A Skirmish scene loaded by an earlier test keeps its fog alive; arena tests start without fog.
            foreach (var f in Object.FindObjectsByType<FogOfWar>(FindObjectsSortMode.None)) f.enabled = false;
            // Its AI opponent would start ordering team 1 units around in the arena.
            foreach (var a in Object.FindObjectsByType<AiController>(FindObjectsSortMode.None)) a.enabled = false;
            // And its match referee would end an empty "match" and freeze time.
            foreach (var m in Object.FindObjectsByType<MatchController>(FindObjectsSortMode.None)) m.enabled = false;
            Time.timeScale = 1f;
            InputGate.MatchOver = false;
        }

        public static GameObject Build(float gap = 6f)
        {
            ClearLeftovers();
            var root = new GameObject("TestArena");
            Box(root, "Floor", new Vector3(0, -0.5f, 0), new Vector3(60, 1, 60));
            float half = (60f - gap) * 0.5f;
            Box(root, "WallL", new Vector3(-(gap * 0.5f + half * 0.5f), 1.5f, 0), new Vector3(half, 3, 1));
            Box(root, "WallR", new Vector3(gap * 0.5f + half * 0.5f, 1.5f, 0), new Vector3(half, 3, 1));
            var surface = root.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.Children;
            surface.useGeometry = UnityEngine.AI.NavMeshCollectGeometry.PhysicsColliders;
            surface.BuildNavMesh();
            return root;
        }

        static void Box(GameObject root, string name, Vector3 pos, Vector3 scale)
        {
            var b = GameObject.CreatePrimitive(PrimitiveType.Cube);
            b.name = name;
            b.transform.SetParent(root.transform, false);
            b.transform.localPosition = pos;
            b.transform.localScale = scale;
        }
    }
}
