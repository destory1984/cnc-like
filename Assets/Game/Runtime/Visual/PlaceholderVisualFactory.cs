using System.Collections.Generic;
using UnityEngine;

namespace Game
{
    /// <summary>
    /// Builds the primitive-shape look of a unit. Kept apart from unit logic so a real
    /// model can replace it later without touching gameplay code.
    /// </summary>
    public static class PlaceholderVisualFactory
    {
        static readonly Dictionary<int, Material> TeamMaterials = new Dictionary<int, Material>();

        public static GameObject Build(UnitDef def, int team, Transform parent)
        {
            var go = GameObject.CreatePrimitive(ToPrimitive(def.shape));
            go.name = "Visual";
            go.transform.SetParent(parent, false);
            go.transform.localScale = def.size;
            go.transform.localPosition = new Vector3(0f, CenterHeight(def), 0f);
            go.GetComponent<Renderer>().sharedMaterial = MaterialFor(team);
            return go;
        }

        /// <summary>Height of the visual's center above the unit's root.</summary>
        public static float CenterHeight(UnitDef def)
        {
            if (def.isAir) return 0f;
            // Unity's capsule and cylinder are 2 units tall at scale 1; cube and sphere are 1.
            bool tall = def.shape == PlaceholderShape.Capsule || def.shape == PlaceholderShape.Cylinder;
            return tall ? def.size.y : def.size.y * 0.5f;
        }

        public static Material MaterialFor(int team)
        {
            if (TeamMaterials.TryGetValue(team, out var m) && m != null) return m;
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            m = new Material(shader) { name = $"Team{team}" };
            m.SetColor("_BaseColor", TeamColors.For(team));
            TeamMaterials[team] = m;
            return m;
        }

        static PrimitiveType ToPrimitive(PlaceholderShape s) => s switch
        {
            PlaceholderShape.Box => PrimitiveType.Cube,
            PlaceholderShape.Cylinder => PrimitiveType.Cylinder,
            PlaceholderShape.Sphere => PrimitiveType.Sphere,
            _ => PrimitiveType.Capsule,
        };
    }
}
