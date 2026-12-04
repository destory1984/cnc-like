using Unity.AI.Navigation;
using UnityEngine;

namespace Game
{
    /// <summary>Starts a 1v1 skirmish: each team gets a finished HQ, one harvester and starting credits.</summary>
    public class SkirmishSetup : MonoBehaviour
    {
        public const int StartingCredits = 2500;
        const int PatchesPerCluster = 8;
        const float PatchSpacing = 2.6f;
        const float StartKnownRadius = 32f;

        public DamageTable damageTable;
        public FeedbackConfig feedback;
        public NavMeshSurface surface;
        public BuildingDef hq;
        public UnitDef harvester;
        public Vector3 team0Base = new Vector3(30, 0, 30);
        public Vector3 team1Base = new Vector3(170, 0, 170);

        /// <summary>Two clusters per base plus a contested pair on either side of the middle ridge.</summary>
        public static readonly Vector3[] ClusterCenters =
        {
            new Vector3(54, 0, 26), new Vector3(26, 0, 54),
            new Vector3(146, 0, 174), new Vector3(174, 0, 146),
            new Vector3(100, 0, 86), new Vector3(100, 0, 114),
        };

        void Awake()
        {
            CombatRules.Table = damageTable;
            FeedbackConfig.Active = feedback;
            var fog = GetComponent<FogOfWar>();
            if (fog == null) fog = gameObject.AddComponent<FogOfWar>();
            fog.Map = new Rect(0, 0, 200, 200);
            Builder.MapBounds = new Rect(0, 0, 200, 200);
            if (surface != null) surface.BuildNavMesh();

            foreach (var c in ClusterCenters) SpawnCluster(c);
            SetupTeam(0, team0Base);
            SetupTeam(1, team1Base);
            // Each side knows the ground around its own start, including its two mineral clusters.
            fog.Grid(0).Reveal(new Vector2(team0Base.x, team0Base.z), StartKnownRadius);
            fog.Grid(1).Reveal(new Vector2(team1Base.x, team1Base.z), StartKnownRadius);
            fog.Refresh(); // bases are in sight from the first frame; the rest of the start area stays explored
        }

        void SetupTeam(int team, Vector3 basePos)
        {
            BuildingFactory.Spawn(hq, team, basePos, false);
            var towardCenter = (new Vector3(100, 0, 100) - basePos).normalized;
            UnitFactory.Spawn(harvester, team, basePos + towardCenter * 7f);
            // Leftovers from an earlier scene in the same play session must not carry over.
            var wallet = TeamState.Get(team).Wallet;
            wallet.SpendUpTo(wallet.Credits);
            wallet.Add(StartingCredits);
        }

        static void SpawnCluster(Vector3 center)
        {
            for (int i = 0; i < PatchesPerCluster; i++)
            {
                float x = (i % 4 - 1.5f) * PatchSpacing;
                float z = (i / 4 - 0.5f) * PatchSpacing;
                MineralField.Spawn(center + new Vector3(x, 0, z));
            }
        }
    }
}
