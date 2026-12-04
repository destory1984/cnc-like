using UnityEngine;

namespace Game
{
    /// <summary>Raises a placed building out of the ground while its cost is paid over time.</summary>
    [RequireComponent(typeof(Building))]
    public class ConstructionSite : MonoBehaviour
    {
        public BuildProgress Progress { get; private set; }

        Building building;
        TeamState team;
        Transform visual;
        float centerY;
        float shownFraction;

        public void Init(Building b)
        {
            building = b;
            team = TeamState.Get(b.Unit.Team);
            Progress = new BuildProgress(b.Def.cost, b.Def.buildSeconds);
            visual = transform.Find("Visual");
            centerY = PlaceholderVisualFactory.CenterHeight(b.Def);
            Apply();
        }

        bool cancelled;

        /// <summary>Stops construction, refunds what was paid and removes the site.</summary>
        public bool Cancel()
        {
            if (cancelled || building == null) return false;
            cancelled = true;
            team.Wallet.Add(Progress.Paid);
            building.Remove();
            Destroy(building.gameObject);
            return true;
        }

        void Update()
        {
            if (cancelled || building == null || building.Unit.Health.IsDead) return;
            Progress.Tick(Time.deltaTime, team.Power.SpeedFactor, team.Wallet);
            float grown = Progress.Fraction - shownFraction;
            if (grown > 0f)
                building.Unit.Health.Restore(grown * building.Def.maxHp * (1f - BuildingFactory.ConstructionStartHp));
            shownFraction = Progress.Fraction;
            Apply();
            if (Progress.Done)
            {
                building.Complete();
                Destroy(this);
            }
        }

        void Apply()
        {
            if (visual == null) return;
            float sink = (1f - Progress.Fraction) * building.Def.size.y;
            visual.localPosition = new Vector3(0f, centerY - sink, 0f);
        }
    }
}
