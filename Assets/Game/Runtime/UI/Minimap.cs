using UnityEngine;

namespace Game
{
    /// <summary>
    /// Bottom-left overview: terrain, fog, units and the camera's view. Left click or drag moves the camera,
    /// right click sends the selection there.
    /// </summary>
    public class Minimap : MonoBehaviour
    {
        public const float Size = 200f;
        public const float Margin = 8f;
        public const int Resolution = 128;
        const float RepaintSeconds = 0.25f;

        static readonly Color32 Ground = new Color32(74, 80, 52, 255);
        static readonly Color32 Rock = new Color32(120, 116, 108, 255);
        static readonly Color32 Mineral = new Color32(70, 220, 210, 255);

        public int LocalTeam = 0;
        public Rect Map = new Rect(0, 0, 200, 200);
        public Camera cam;
        public RtsCameraController camCtl;
        public SelectionController selection;

        public Texture2D Texture { get; private set; }
        public Rect ScreenRect => new Rect(Margin, Screen.height - Margin - Size, Size, Size);

        Color32[] terrain;
        Color32[] pixels;
        float repaintLeft;
        bool dragging;
        public bool Dragging => dragging;

        /// <summary>Starts a camera drag (a left press on the minimap).</summary>
        public void BeginDrag() => dragging = true;

        /// <summary>Ends the drag once the button is up, even if another GUI ate the release.</summary>
        public void EndDragIfReleased(bool leftHeld)
        {
            if (!leftHeld) dragging = false;
        }

        void Start()
        {
            if (cam == null) cam = Camera.main;
            if (camCtl == null && cam != null) camCtl = cam.GetComponent<RtsCameraController>();
            if (selection == null) selection = FindAnyObjectByType<SelectionController>();
            Texture = new Texture2D(Resolution, Resolution, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                name = "Minimap",
            };
            pixels = new Color32[Resolution * Resolution];
            BakeTerrain();
            Repaint();
        }

        void OnDestroy()
        {
            if (Texture != null) Destroy(Texture);
            InputGate.MinimapRect = Rect.zero;
        }

        void Update()
        {
            InputGate.MinimapRect = ScreenRect;
            var mouse = UnityEngine.InputSystem.Mouse.current;
            if (dragging && mouse != null) EndDragIfReleased(mouse.leftButton.isPressed);
            repaintLeft -= Time.unscaledDeltaTime;
            if (repaintLeft > 0f) return;
            repaintLeft = RepaintSeconds;
            Repaint();
        }

        /// <summary>Texture pixel for a world position.</summary>
        public Vector2Int PixelOf(Vector3 world)
        {
            int x = Mathf.Clamp(Mathf.FloorToInt((world.x - Map.xMin) / Map.width * Resolution), 0, Resolution - 1);
            int z = Mathf.Clamp(Mathf.FloorToInt((world.z - Map.yMin) / Map.height * Resolution), 0, Resolution - 1);
            return new Vector2Int(x, z);
        }

        Vector3 WorldOfPixel(int x, int z) =>
            new Vector3(Map.xMin + (x + 0.5f) * Map.width / Resolution, 0f, Map.yMin + (z + 0.5f) * Map.height / Resolution);

        /// <summary>Handles a click at a GUI position. False when it is outside the minimap.</summary>
        public bool HandleClick(Vector2 gui, int button)
        {
            var rect = ScreenRect;
            if (!MinimapMath.Contains(rect, gui)) return false;
            var world = MinimapMath.MinimapToWorld(gui, Map, rect);
            if (button == 0)
            {
                if (camCtl != null) camCtl.JumpTo(world);
            }
            else if (button == 1 && (InputGate.PlacementActive || InputGate.TargetingActive))
            {
                // Right-click backs out of placing or aiming, as it does on the battlefield; no move order.
                InputGate.StartMode(this);
            }
            else if (button == 1 && InputGate.ClickConsumedThisFrame)
            {
                // The same right-click already backed out of placing or aiming earlier this frame.
            }
            else if (button == 1 && !InputGate.MatchOver && selection != null && selection.Selection.Items.Count > 0)
            {
                CommandController.IssueMove(selection.Selection.Items, world);
                CommandMarker.ShowMove(world);
            }
            return true;
        }

        void BakeTerrain()
        {
            terrain = new Color32[Resolution * Resolution];
            for (int z = 0; z < Resolution; z++)
                for (int x = 0; x < Resolution; x++)
                {
                    var p = WorldOfPixel(x, z);
                    bool rock = Physics.Raycast(p + Vector3.up * 50f, Vector3.down, out var hit, 60f, ~(1 << FogPresenter.HiddenLayer),
                                    QueryTriggerInteraction.Ignore)
                                && hit.point.y > 0.5f && hit.collider.GetComponentInParent<Unit>() == null
                                && hit.collider.GetComponentInParent<MineralField>() == null;
                    terrain[z * Resolution + x] = rock ? Rock : Ground;
                }
        }

        void Repaint()
        {
            if (Texture == null) return;
            System.Array.Copy(terrain, pixels, pixels.Length);
            var fog = FogOfWar.Active;
            var grid = fog != null ? fog.Grid(LocalTeam) : null;

            foreach (var m in MineralField.All)
                if (m != null && m.IsMineable) Plot(m.transform.position, 1, Mineral);

            var all = UnitRegistry.All;
            for (int i = 0; i < all.Count; i++)
            {
                var u = all[i];
                if (u == null || u.Def == null || u.Health.IsDead) continue;
                if (u.Team != LocalTeam && !FogPresenter.ShownToLocal(u)) continue;
                int r = u.IsBuilding ? Mathf.Max(1, Mathf.RoundToInt(Mathf.Max(u.Def.size.x, u.Def.size.z) * 0.5f * Resolution / Map.width)) : 0;
                Plot(u.transform.position, r, TeamColors.For(u.Team));
            }

            if (grid != null)
                for (int z = 0; z < Resolution; z++)
                    for (int x = 0; x < Resolution; x++)
                    {
                        var s = grid.At(WorldOfPixel(x, z));
                        if (s == FogState.Visible) continue;
                        int k = z * Resolution + x;
                        var c = pixels[k];
                        pixels[k] = s == FogState.Unseen ? new Color32(0, 0, 0, 255)
                            : new Color32((byte)(c.r / 2), (byte)(c.g / 2), (byte)(c.b / 2), 255);
                    }
            Texture.SetPixels32(pixels);
            Texture.Apply(false);
        }

        void Plot(Vector3 world, int radius, Color32 c)
        {
            var p = PixelOf(world);
            for (int z = p.y - radius; z <= p.y + radius; z++)
                for (int x = p.x - radius; x <= p.x + radius; x++)
                    if (x >= 0 && z >= 0 && x < Resolution && z < Resolution) pixels[z * Resolution + x] = c;
        }

        void OnGUI()
        {
            if (Texture == null) return;
            var rect = ScreenRect;
            var e = Event.current;
            if (e.type == EventType.MouseDown && rect.Contains(e.mousePosition))
            {
                dragging = e.button == 0;
                HandleClick(e.mousePosition, e.button);
                e.Use();
            }
            else if (e.type == EventType.MouseDrag && dragging)
            {
                HandleClick(new Vector2(Mathf.Clamp(e.mousePosition.x, rect.xMin, rect.xMax - 0.01f),
                    Mathf.Clamp(e.mousePosition.y, rect.yMin, rect.yMax - 0.01f)), 0);
                e.Use();
            }
            else if (e.type == EventType.MouseUp && dragging)
            {
                dragging = false;
                e.Use();
            }

            if (e.type != EventType.Repaint) return;
            GUI.color = new Color(0f, 0f, 0f, 0.85f);
            GUI.DrawTexture(new Rect(rect.x - 3, rect.y - 3, rect.width + 6, rect.height + 6), Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.DrawTexture(rect, Texture);
            DrawViewBox(rect);
        }

        void DrawViewBox(Rect rect)
        {
            if (cam == null) return;
            var ground = new Plane(Vector3.up, Vector3.zero);
            var corners = new Vector2[4];
            var vp = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) };
            for (int i = 0; i < 4; i++)
            {
                var ray = cam.ViewportPointToRay(vp[i]);
                if (!ground.Raycast(ray, out float t)) return;
                corners[i] = MinimapMath.WorldToMinimap(ray.GetPoint(t), Map, rect);
            }
            for (int i = 0; i < 4; i++) Line(corners[i], corners[(i + 1) % 4]);
        }

        static void Line(Vector2 a, Vector2 b)
        {
            var d = b - a;
            float len = d.magnitude;
            if (len < 0.5f) return;
            var saved = GUI.matrix;
            GUIUtility.RotateAroundPivot(Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg, a);
            GUI.DrawTexture(new Rect(a.x, a.y - 1f, len, 2f), Texture2D.whiteTexture);
            GUI.matrix = saved;
        }
    }
}
