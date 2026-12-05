using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game
{
    /// <summary>Pooled explosion / smoke particles, sized by event importance, plus vehicle debris.</summary>
    public class ImpactEffects : MonoBehaviour
    {
        const float EffectSeconds = 1.2f;
        const float DebrisSeconds = 2f;

        public static ImpactEffects Instance { get; private set; }

        /// <summary>Raised for every effect played: size and world position.</summary>
        public static event Action<ImpactSize, Vector3> Played;

        readonly Dictionary<ImpactSize, List<ParticleSystem>> pools = new Dictionary<ImpactSize, List<ParticleSystem>>();
        readonly Dictionary<ParticleSystem, float> busyUntil = new Dictionary<ParticleSystem, float>();
        Material particleMat, debrisMat;

        static ImpactEffects Ensure()
        {
            if (Instance == null) Instance = new GameObject("ImpactEffects").AddComponent<ImpactEffects>();
            return Instance;
        }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            Projectile.Impact += OnProjectileImpact;
            Unit.AnyDied += OnUnitDied;
        }

        void OnDestroy()
        {
            Projectile.Impact -= OnProjectileImpact;
            Unit.AnyDied -= OnUnitDied;
            if (Instance == this) Instance = null;
        }

        // Fights inside the fog must not show up as explosions the player can see.
        static void OnProjectileImpact(WeaponDef w, Vector3 at)
        {
            if (FogPresenter.PositionShownToLocal(at)) Play(w.impactSize, at);
        }

        void OnUnitDied(Unit u)
        {
            // In sight now: a remembered building dying in the fog stays silent.
            if (!FogPresenter.BarAllowed(u)) return;
            Play(u.Def.deathSize, u.AimPoint);
            if (u.Def.deathSize != ImpactSize.Small) SpawnDebris(u);
        }

        public static void Play(ImpactSize size, Vector3 pos)
        {
            var fx = Ensure();
            var ps = fx.Get(size);
            ps.transform.position = pos;
            ps.Play(true);
            fx.busyUntil[ps] = Time.time + EffectSeconds;
            Played?.Invoke(size, pos);
        }

        public int PooledCount(ImpactSize size) => pools.TryGetValue(size, out var l) ? l.Count : 0;

        ParticleSystem Get(ImpactSize size)
        {
            if (!pools.TryGetValue(size, out var list)) pools[size] = list = new List<ParticleSystem>();
            foreach (var p in list)
                if (busyUntil.TryGetValue(p, out var t) && Time.time >= t) return p;
            var ps = Create(size);
            list.Add(ps);
            return ps;
        }

        ParticleSystem Create(ImpactSize size)
        {
            var prof = FeedbackConfig.Active.Get(size);
            var go = new GameObject($"FX-{size}");
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 0.2f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.9f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.5f * prof.scale, 4f * prof.scale);
            main.startSize = new ParticleSystem.MinMaxCurve(0.3f * prof.scale, 0.8f * prof.scale);
            main.gravityModifier = -0.1f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)prof.particles) });
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.2f * prof.scale;
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(new Color(1f, 0.8f, 0.3f), 0f), new GradientColorKey(new Color(0.9f, 0.3f, 0.1f), 0.25f), new GradientColorKey(new Color(0.25f, 0.25f, 0.25f), 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.8f, 0.4f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = ParticleMat();
            return ps;
        }

        static GameObjectPool debrisPool;
        /// <summary>Wreck chunks thrown by dying vehicles and buildings.</summary>
        public static GameObjectPool DebrisPool => debrisPool ??= new GameObjectPool("Debris", CreateDebris);

        static GameObject CreateDebris()
        {
            var c = GameObject.CreatePrimitive(PrimitiveType.Cube);
            c.name = "Debris";
            c.GetComponent<Renderer>().sharedMaterial = Ensure().DebrisMat();
            c.AddComponent<Rigidbody>();
            return c;
        }

        void SpawnDebris(Unit u)
        {
            int n = UnityEngine.Random.Range(4, 7);
            for (int i = 0; i < n; i++)
            {
                var c = DebrisPool.Get();
                c.transform.SetPositionAndRotation(u.AimPoint + UnityEngine.Random.insideUnitSphere * 0.5f, UnityEngine.Random.rotation);
                c.transform.localScale = Vector3.one * UnityEngine.Random.Range(0.15f, 0.35f);
                var rb = c.GetComponent<Rigidbody>();
                rb.position = c.transform.position;
                rb.rotation = c.transform.rotation;
                rb.linearVelocity = new Vector3(UnityEngine.Random.Range(-3f, 3f), UnityEngine.Random.Range(3f, 6f), UnityEngine.Random.Range(-3f, 3f));
                rb.angularVelocity = UnityEngine.Random.insideUnitSphere * 10f;
                DebrisPool.ReleaseAfter(c, DebrisSeconds);
            }
        }

        Material ParticleMat()
        {
            if (particleMat != null) return particleMat;
            particleMat = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
            particleMat.SetColor("_BaseColor", Color.white);
            return particleMat;
        }

        Material DebrisMat()
        {
            if (debrisMat != null) return debrisMat;
            debrisMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            debrisMat.SetColor("_BaseColor", new Color(0.15f, 0.15f, 0.15f));
            return debrisMat;
        }
    }
}
