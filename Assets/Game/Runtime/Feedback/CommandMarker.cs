using UnityEngine;

namespace Game
{
    /// <summary>Short-lived ring on the ground: green for move orders, red on attack targets.</summary>
    public class CommandMarker : MonoBehaviour
    {
        public const float MoveSeconds = 0.5f;
        public const float AttackSeconds = 0.6f;

        static readonly System.Collections.Generic.Dictionary<Color, Material> Materials =
            new System.Collections.Generic.Dictionary<Color, Material>();

        float life, left, startScale;
        Transform follow;

        public static void ShowMove(Vector3 pos) => Spawn(pos, new Color(0.3f, 1f, 0.4f), 1.6f, MoveSeconds, null);

        public static void ShowAttack(Unit target) =>
            Spawn(target.transform.position, new Color(1f, 0.2f, 0.15f), Mathf.Max(target.Def.size.x, target.Def.size.z) * 1.6f, AttackSeconds, target.transform);

        static void Spawn(Vector3 pos, Color c, float scale, float seconds, Transform follow)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = "CommandMarker";
            Destroy(go.GetComponent<Collider>());
            go.transform.position = new Vector3(pos.x, 0.06f, pos.z);
            go.transform.localScale = new Vector3(scale, 0.01f, scale);
            if (!Materials.TryGetValue(c, out var m) || m == null)
            {
                m = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { name = "CommandMarker" };
                m.SetColor("_BaseColor", c);
                Materials[c] = m;
            }
            go.GetComponent<Renderer>().sharedMaterial = m;
            var marker = go.AddComponent<CommandMarker>();
            marker.life = marker.left = seconds;
            marker.startScale = scale;
            marker.follow = follow;
        }

        void Update()
        {
            left -= Time.deltaTime;
            if (left <= 0f) { Destroy(gameObject); return; }
            float s = startScale * (0.3f + 0.7f * left / life);
            transform.localScale = new Vector3(s, 0.01f, s);
            if (follow != null) transform.position = new Vector3(follow.position.x, 0.06f, follow.position.z);
        }
    }
}
