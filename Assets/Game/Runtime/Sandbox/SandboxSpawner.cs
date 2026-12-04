using Unity.AI.Navigation;
using UnityEngine;

namespace Game
{
    /// <summary>Sets up combat data, bakes the NavMesh and places both teams in the sandbox.</summary>
    public class SandboxSpawner : MonoBehaviour
    {
        public UnitDef[] unitTypes;
        public DamageTable damageTable;
        public FeedbackConfig feedback;
        public NavMeshSurface surface;
        public int perType = 3;
        public Vector3 team0Base = new Vector3(30, 0, 30);
        public Vector3 team1Base = new Vector3(170, 0, 170);
        public float spacing = 3.5f;

        void Awake()
        {
            CombatRules.Table = damageTable;
            FeedbackConfig.Active = feedback;
            Visibility.Current = new AlwaysVisible();
            if (surface != null) surface.BuildNavMesh();
            Place(0, team0Base, 1f);
            Place(1, team1Base, -1f);
        }

        void Place(int team, Vector3 origin, float dir)
        {
            for (int row = 0; row < unitTypes.Length; row++)
            {
                for (int i = 0; i < perType; i++)
                {
                    // Rows run diagonally so each team faces the map center.
                    var offset = new Vector3((i - (perType - 1) * 0.5f) * spacing, 0f, 0f);
                    offset = Quaternion.Euler(0f, -45f, 0f) * offset;
                    var back = new Vector3(-1f, 0f, -1f).normalized * row * spacing * dir;
                    UnitFactory.Spawn(unitTypes[row], team, origin + offset + back);
                }
            }
        }
    }
}
