using UnityEngine;

namespace Game
{
    /// <summary>Thin shell tying a unit's data, team, health and movement together.</summary>
    public class Unit : MonoBehaviour
    {
        const float DestroyDelay = 0.1f;

        public UnitDef Def { get; private set; }
        public int Team { get; private set; }
        public Health Health { get; private set; }
        public IMover Mover { get; private set; }
        public bool IsAir => Def != null && Def.isAir;
        public bool Selected { get; set; }
        public bool IsBuilding => Def is BuildingDef;

        /// <summary>Raised once when any unit dies (before its object is destroyed).</summary>
        public static event System.Action<Unit> AnyDied;

        /// <summary>World point other units aim at and the selection box tests.</summary>
        public Vector3 AimPoint => transform.position + Vector3.up * (Def != null ? PlaceholderVisualFactory.CenterHeight(Def) : 0f);

        public void Init(UnitDef def, int team) => Init(def, team, def.maxHp);

        public void Init(UnitDef def, int team, float startHp)
        {
            Def = def;
            Team = team;
            Health = new Health(def.maxHp, startHp);
            Health.Died += OnDied;
            PlaceholderVisualFactory.Build(def, team, transform);
            Mover = GetComponent<IMover>();
            UnitRegistry.Register(this);
        }

        /// <summary>Called by movement components added after Init.</summary>
        public void SetMover(IMover mover) => Mover = mover;

        void OnDied()
        {
            UnitRegistry.Unregister(this);
            AnyDied?.Invoke(this);
            if (Application.isPlaying) Destroy(gameObject, DestroyDelay);
        }

        void OnDestroy() => UnitRegistry.Unregister(this);
    }
}
