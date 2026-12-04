using UnityEngine;

namespace Game
{
    /// <summary>World-space text that rises and fades, e.g. "+200" over a refinery.</summary>
    public class FloatingText : MonoBehaviour
    {
        const float Seconds = 1f;
        const float Rise = 2f;

        TextMesh text;
        Color color;
        float age;

        public static void Spawn(string s, Vector3 pos, Color c)
        {
            var go = new GameObject("FloatingText");
            go.transform.position = pos;
            var t = go.AddComponent<TextMesh>();
            t.text = s;
            t.fontSize = 64;
            t.characterSize = 0.08f;
            t.anchor = TextAnchor.MiddleCenter;
            t.alignment = TextAlignment.Center;
            t.color = c;
            t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            go.GetComponent<MeshRenderer>().sharedMaterial = t.font.material;
            var f = go.AddComponent<FloatingText>();
            f.text = t;
            f.color = c;
        }

        void Update()
        {
            age += Time.deltaTime;
            if (age >= Seconds) { Destroy(gameObject); return; }
            transform.position += Vector3.up * (Rise / Seconds) * Time.deltaTime;
            var cam = Camera.main;
            if (cam != null) transform.rotation = cam.transform.rotation;
            text.color = new Color(color.r, color.g, color.b, 1f - age / Seconds);
        }
    }
}
