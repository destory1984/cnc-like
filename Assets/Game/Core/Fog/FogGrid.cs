using UnityEngine;

namespace Game
{
    public enum FogState : byte { Unseen, Explored, Visible }

    /// <summary>One team's fog of war on a square grid over the map's ground plane (x, z).</summary>
    public class FogGrid
    {
        public const float DefaultCellSize = 2f;

        public Rect Map { get; }
        public float CellSize { get; }
        public int Width { get; }
        public int Height { get; }

        readonly FogState[] cells;

        public FogGrid(Rect map, float cellSize)
        {
            Map = map;
            CellSize = cellSize;
            Width = Mathf.CeilToInt(map.width / cellSize);
            Height = Mathf.CeilToInt(map.height / cellSize);
            cells = new FogState[Width * Height];
        }

        /// <summary>Starts a new sight pass: what was visible is now only remembered.</summary>
        public void BeginTick()
        {
            for (int i = 0; i < cells.Length; i++)
                if (cells[i] == FogState.Visible) cells[i] = FogState.Explored;
        }

        /// <summary>Marks every cell whose center lies within the circle as visible.</summary>
        public void Reveal(Vector2 center, float radius)
        {
            int x0 = Mathf.Max(0, Mathf.FloorToInt((center.x - radius - Map.xMin) / CellSize));
            int x1 = Mathf.Min(Width - 1, Mathf.FloorToInt((center.x + radius - Map.xMin) / CellSize));
            int z0 = Mathf.Max(0, Mathf.FloorToInt((center.y - radius - Map.yMin) / CellSize));
            int z1 = Mathf.Min(Height - 1, Mathf.FloorToInt((center.y + radius - Map.yMin) / CellSize));
            float r2 = radius * radius;
            for (int z = z0; z <= z1; z++)
            {
                float cz = Map.yMin + (z + 0.5f) * CellSize - center.y;
                for (int x = x0; x <= x1; x++)
                {
                    float cx = Map.xMin + (x + 0.5f) * CellSize - center.x;
                    if (cx * cx + cz * cz <= r2) cells[z * Width + x] = FogState.Visible;
                }
            }
        }

        public FogState Get(int x, int z) => cells[z * Width + x];

        public bool TryCell(Vector3 world, out int x, out int z)
        {
            x = Mathf.FloorToInt((world.x - Map.xMin) / CellSize);
            z = Mathf.FloorToInt((world.z - Map.yMin) / CellSize);
            return x >= 0 && z >= 0 && x < Width && z < Height;
        }

        public FogState At(Vector3 world) => TryCell(world, out int x, out int z) ? Get(x, z) : FogState.Unseen;
        public bool IsVisible(Vector3 world) => At(world) == FogState.Visible;
        public bool IsExplored(Vector3 world) => At(world) != FogState.Unseen;
    }
}
