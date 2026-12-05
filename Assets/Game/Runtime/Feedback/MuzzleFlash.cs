using UnityEngine;

namespace Game
{
    /// <summary>Muzzle flash on every shot, plus a tracer line for instant-hit weapons.</summary>
    public class MuzzleFlash : MonoBehaviour
    {
        const float FlashSeconds = 0.05f;
        const float TracerSeconds = 0.06f;
        static Material flashMat, tracerMat;

        WeaponController weapon;
        WeaponDef def;

        public void Bind(WeaponController w, WeaponDef d)
        {
            weapon = w;
            def = d;
            weapon.Fired += OnFired;
        }

        void OnFired(Unit target)
        {
            if (target == null) return;
            // A shooter the player cannot see must not give itself away.
            if (!FogPresenter.ShownToLocal(weapon.GetComponent<Unit>())) return;
            float s = FeedbackConfig.Active.Get(def.impactSize).scale;
            Vector3 muzzle = weapon.MuzzlePoint;

            var flash = FlashPool.Get();
            flash.transform.position = muzzle;
            flash.transform.localScale = Vector3.one * 0.35f * s;
            // Rifle fire is the most frequent event: no light for it, only for heavier guns.
            var light = flash.GetComponent<Light>();
            light.enabled = def.impactSize != ImpactSize.Small;
            light.range = 3f * s;
            FlashPool.ReleaseAfter(flash, FlashSeconds);

            if (def.projectileSpeed <= 0f)
            {
                var go = TracerPool.Get();
                var lr = go.GetComponent<LineRenderer>();
                lr.SetPosition(0, muzzle);
                lr.SetPosition(1, target.AimPoint);
                lr.startWidth = lr.endWidth = 0.05f * Mathf.Max(1f, s);
                TracerPool.ReleaseAfter(go, TracerSeconds);
            }
        }

        static GameObjectPool flashPool, tracerPool;
        public static GameObjectPool FlashPool => flashPool ??= new GameObjectPool("MuzzleFlash", CreateFlash);
        public static GameObjectPool TracerPool => tracerPool ??= new GameObjectPool("Tracer", CreateTracer);

        static GameObject CreateFlash()
        {
            var flash = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            flash.name = "MuzzleFlash";
            Destroy(flash.GetComponent<Collider>());
            var r = flash.GetComponent<Renderer>();
            r.sharedMaterial = FlashMat();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var light = flash.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, 0.75f, 0.35f);
            light.intensity = 3f;
            return flash;
        }

        static GameObject CreateTracer()
        {
            var go = new GameObject("Tracer");
            var lr = go.AddComponent<LineRenderer>();
            lr.positionCount = 2;
            lr.sharedMaterial = TracerMat();
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go;
        }

        static Material FlashMat()
        {
            if (flashMat != null) return flashMat;
            flashMat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            flashMat.SetColor("_BaseColor", new Color(1f, 0.85f, 0.4f));
            return flashMat;
        }

        static Material TracerMat()
        {
            if (tracerMat != null) return tracerMat;
            tracerMat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            tracerMat.SetColor("_BaseColor", new Color(1f, 0.95f, 0.6f));
            return tracerMat;
        }
    }
}
