using UnityEngine;

namespace Game
{
    /// <summary>
    /// Billboard bar over the unit. Shown when damaged or selected. A yellow trail shrinks
    /// after the green fill so the size of each hit is readable.
    /// </summary>
    public class HealthBar : MonoBehaviour
    {
        const float BaseWidth = 1.6f;
        const float Height = 0.2f;
        const float TrailSeconds = 0.4f;

        static readonly System.Collections.Generic.Dictionary<Color, Material> Materials =
            new System.Collections.Generic.Dictionary<Color, Material>();

        Unit unit;
        float Width = BaseWidth;
        Transform fill, trail, root;
        float trailFrac = 1f;
        float trailFrom = 1f;
        float trailT = 1f;

        public bool Visible => root != null && root.gameObject.activeSelf;

        public void Bind(Unit u)
        {
            unit = u;
            Width = Mathf.Max(BaseWidth, Mathf.Max(u.Def.size.x, u.Def.size.z));
            root = new GameObject("HealthBar").transform;
            root.SetParent(u.transform, false);
            float top = PlaceholderVisualFactory.CenterHeight(u.Def) + u.Def.size.y + 0.6f;
            root.localPosition = new Vector3(0f, top, 0f);
            Quad("Back", new Color(0f, 0f, 0f, 0.8f), 0f);
            trail = Quad("Trail", new Color(1f, 0.85f, 0.2f), -0.01f);
            fill = Quad("Fill", new Color(0.3f, 1f, 0.35f), -0.02f);
            u.Health.Damaged += _ => { trailFrom = trailFrac; trailT = 0f; };
            root.gameObject.SetActive(false);
        }

        Transform Quad(string name, Color c, float z)
        {
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            q.name = name;
            Destroy(q.GetComponent<Collider>());
            q.transform.SetParent(root, false);
            q.transform.localPosition = new Vector3(0f, 0f, z);
            q.transform.localScale = new Vector3(Width, Height, 1f);
            q.GetComponent<Renderer>().sharedMaterial = SharedMaterial(c);
            q.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return q.transform;
        }

        static Material SharedMaterial(Color c)
        {
            if (Materials.TryGetValue(c, out var m) && m != null) return m;
            m = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { name = "HealthBar" };
            m.SetColor("_BaseColor", c);
            Materials[c] = m;
            return m;
        }

        void LateUpdate()
        {
            if (unit == null || unit.Health == null) return;
            float frac = unit.Health.Fraction;
            bool show = unit.Selected || frac < 0.999f;
            if (root.gameObject.activeSelf != show) root.gameObject.SetActive(show);
            if (!show) return;

            trailT = Mathf.Min(1f, trailT + Time.deltaTime / TrailSeconds);
            trailFrac = Mathf.Lerp(trailFrom, frac, trailT);
            SetBar(fill, frac);
            SetBar(trail, Mathf.Max(trailFrac, frac));

            var cam = Camera.main;
            if (cam != null) root.rotation = cam.transform.rotation;
        }

        void SetBar(Transform bar, float f)
        {
            bar.localScale = new Vector3(Width * f, Height, 1f);
            bar.localPosition = new Vector3(-Width * (1f - f) * 0.5f, 0f, bar.localPosition.z);
        }
    }
}
