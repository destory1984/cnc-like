using UnityEngine;

namespace Game
{
    /// <summary>Turns the unit white for a moment when it takes damage.</summary>
    public class HitFlash : MonoBehaviour
    {
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        Renderer[] renderers;
        MaterialPropertyBlock mpb;
        Color baseColor;
        float left;

        public void Bind(Unit unit)
        {
            renderers = unit.transform.Find("Visual").GetComponentsInChildren<Renderer>();
            mpb = new MaterialPropertyBlock();
            baseColor = TeamColors.For(unit.Team);
            unit.Health.Damaged += _ => Flash();
            Apply(baseColor);
        }

        void Flash()
        {
            left = FeedbackConfig.Active.hitFlashSeconds;
            Apply(Color.white);
        }

        void Update()
        {
            if (left <= 0f) return;
            left -= Time.deltaTime;
            if (left <= 0f) Apply(baseColor);
        }

        void Apply(Color c)
        {
            foreach (var r in renderers)
            {
                if (r == null) continue;
                r.GetPropertyBlock(mpb);
                mpb.SetColor(BaseColor, c);
                r.SetPropertyBlock(mpb);
            }
        }
    }
}
