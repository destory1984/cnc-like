using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game
{
    /// <summary>
    /// Reuses short-lived objects (shells, flashes, tracers, debris) instead of creating and destroying
    /// them on every shot. Parked objects are inactive children of a hidden root; when the root goes
    /// with a scene change, the pool starts empty again.
    /// </summary>
    public class GameObjectPool
    {
        static readonly List<GameObjectPool> All = new List<GameObjectPool>();

        readonly string name;
        readonly Func<GameObject> create;
        readonly Stack<GameObject> free = new Stack<GameObject>();
        Transform root;

        public int Created { get; private set; }
        public int Free => free.Count;

        public GameObjectPool(string name, Func<GameObject> create)
        {
            this.name = name;
            this.create = create;
            All.Add(this);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetAll()
        {
            foreach (var p in All) p.Forget();
            PoolTicker.Pending.Clear();
        }

        void Forget()
        {
            free.Clear();
            root = null;
        }

        Transform Root()
        {
            if (root != null) return root;
            // The old root (and everything parked under it) went with the scene.
            free.Clear();
            var go = new GameObject($"Pool-{name}");
            go.hideFlags = HideFlags.HideInHierarchy;
            root = go.transform;
            PoolTicker.Ensure();
            return root;
        }

        public GameObject Get()
        {
            Root();
            while (free.Count > 0)
            {
                var go = free.Pop();
                if (go == null) continue;
                go.transform.SetParent(null, false);
                go.SetActive(true);
                return go;
            }
            Created++;
            return create();
        }

        public void Release(GameObject go)
        {
            if (go == null || !go.activeSelf) return;
            go.SetActive(false);
            go.transform.SetParent(Root(), false);
            free.Push(go);
        }

        public void ReleaseAfter(GameObject go, float seconds)
        {
            PoolTicker.Ensure();
            PoolTicker.Pending.Add(new PoolTicker.Entry { Pool = this, Go = go, At = Time.time + seconds });
        }
    }

    /// <summary>Releases timed pool objects; one list for all pools instead of a coroutine per object.</summary>
    public class PoolTicker : MonoBehaviour
    {
        public struct Entry
        {
            public GameObjectPool Pool;
            public GameObject Go;
            public float At;
        }

        internal static readonly List<Entry> Pending = new List<Entry>();
        static PoolTicker instance;

        internal static void Ensure()
        {
            if (instance != null) return;
            var go = new GameObject("PoolTicker");
            go.hideFlags = HideFlags.HideInHierarchy;
            instance = go.AddComponent<PoolTicker>();
        }

        void OnDestroy()
        {
            if (instance == this) instance = null;
        }

        void Update()
        {
            float now = Time.time;
            for (int i = Pending.Count - 1; i >= 0; i--)
            {
                var e = Pending[i];
                if (e.Go != null && now < e.At) continue;
                Pending.RemoveAt(i);
                e.Pool.Release(e.Go);
            }
        }
    }
}
