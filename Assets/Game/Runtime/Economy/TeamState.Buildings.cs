using System.Collections.Generic;

namespace Game
{
    public partial class TeamState
    {
        readonly List<Building> buildings = new List<Building>();

        /// <summary>All of this team's buildings, including ones still under construction.</summary>
        public IReadOnlyList<Building> Buildings => buildings;

        /// <summary>Completed headquarters.</summary>
        public int HqCount
        {
            get
            {
                int n = 0;
                foreach (var b in buildings) if (b != null && b.IsComplete && b.Def.kind == BuildingKind.HQ) n++;
                return n;
            }
        }

        /// <summary>True when a completed building of this type exists.</summary>
        public bool Has(BuildingDef def)
        {
            foreach (var b in buildings) if (b != null && b.IsComplete && b.Def == def) return true;
            return false;
        }

        internal void Register(Building b)
        {
            if (!buildings.Contains(b)) buildings.Add(b);
        }

        internal void Unregister(Building b) => buildings.Remove(b);
    }
}
