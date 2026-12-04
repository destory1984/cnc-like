using System.Collections.Generic;
using UnityEngine;

namespace Game
{
    /// <summary>One mineral patch. Shrinks as it is mined and slowly grows back.</summary>
    public class MineralField : MonoBehaviour
    {
        public const float Radius = 1.2f;
        const float VisualHeight = 0.8f;
        static readonly List<MineralField> fields = new List<MineralField>();
        static Material material;

        public static IReadOnlyList<MineralField> All => fields;

        /// <summary>Patches below this are left to regrow; trucks move on to fuller ones.</summary>
        public const float MinMineable = 5f;

        public float Max = 600f;
        public float RegrowPerSecond = 0.5f;
        float amount;
        Transform visual;

        public float Amount
        {
            get => amount;
            set { amount = Mathf.Clamp(value, 0f, Max); ApplyVisual(); }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetOnLoad() => fields.Clear();

        public static MineralField Spawn(Vector3 pos)
        {
            var go = new GameObject("Minerals");
            go.transform.position = new Vector3(pos.x, 0f, pos.z);
            var vis = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            vis.name = "Visual";
            vis.transform.SetParent(go.transform, false);
            vis.GetComponent<Renderer>().sharedMaterial = Material();
            var f = go.AddComponent<MineralField>();
            f.visual = vis.transform;
            f.Amount = f.Max;
            return f;
        }

        void OnEnable() { if (!fields.Contains(this)) fields.Add(this); }
        void OnDisable() => fields.Remove(this);

        public bool IsMineable => amount >= MinMineable;

        public float Take(float want)
        {
            float got = Mathf.Min(Mathf.Max(0f, want), amount);
            Amount = amount - got;
            return got;
        }

        void Update()
        {
            if (amount < Max) Amount = amount + RegrowPerSecond * Time.deltaTime;
        }

        void ApplyVisual()
        {
            if (visual == null) return;
            float h = Mathf.Max(0.05f, VisualHeight * amount / Max);
            visual.localScale = new Vector3(Radius * 2f, h * 0.5f, Radius * 2f);
            visual.localPosition = new Vector3(0f, h * 0.5f, 0f);
        }

        static Material Material()
        {
            if (material != null) return material;
            material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "Minerals" };
            material.SetColor("_BaseColor", new Color(0.2f, 0.85f, 0.8f));
            return material;
        }
    }
}
