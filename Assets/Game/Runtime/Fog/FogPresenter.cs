using System.Collections.Generic;
using UnityEngine;

namespace Game
{
    /// <summary>
    /// Draws the local team's fog: a dark sheet over the ground, enemies out of sight moved to a layer the
    /// camera skips, and remembered enemy buildings left standing without health bars.
    /// </summary>
    [RequireComponent(typeof(FogOfWar))]
    public class FogPresenter : MonoBehaviour
    {
        public const int HiddenLayer = 31;
        const float SheetHeight = 0.05f;
        static readonly Color32 Unseen = new Color32(0, 0, 0, 255);
        static readonly Color32 Explored = new Color32(0, 0, 0, 140);
        static readonly Color32 Clear = new Color32(0, 0, 0, 0);

        public int LocalTeam = 0;
        public Camera cam;

        public Texture2D FogTexture { get; private set; }

        static FogPresenter instance;
        FogOfWar fog;
        GameObject sheet;
        Material sheetMat;
        Color32[] pixels;
        readonly Dictionary<Unit, bool> hidden = new Dictionary<Unit, bool>();
        readonly List<Unit> stale = new List<Unit>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => instance = null;

        void OnEnable()
        {
            instance = this;
            fog = GetComponent<FogOfWar>();
            fog.Refreshed += Apply;
        }

        void OnDisable()
        {
            if (fog != null) fog.Refreshed -= Apply;
            if (instance == this) instance = null;
            foreach (var kv in hidden) if (kv.Key != null && kv.Value) SetLayer(kv.Key.transform, 0);
            hidden.Clear();
        }

        void Start()
        {
            if (cam == null) cam = Camera.main;
            if (cam != null) cam.cullingMask &= ~(1 << HiddenLayer);
            // Lights must skip hidden objects too, or their shadows give them away.
            foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (l.type == LightType.Directional) l.cullingMask &= ~(1 << HiddenLayer);
        }

        void OnDestroy()
        {
            if (sheet != null) Destroy(sheet);
            if (sheetMat != null) Destroy(sheetMat);
            if (FogTexture != null) Destroy(FogTexture);
        }

        /// <summary>Whether the local player gets to see this unit at all (in sight, own, or a remembered building).</summary>
        public static bool ShownToLocal(Unit u)
        {
            if (u == null) return false;
            var f = FogOfWar.Active;
            if (instance == null || f == null) return true;
            return f.IsUnitVisibleTo(instance.LocalTeam, u) || f.IsRemembered(instance.LocalTeam, u);
        }

        /// <summary>Whether a spot on the map is in the local player's sight (true when there is no fog).</summary>
        public static bool PositionShownToLocal(Vector3 pos)
        {
            var f = FogOfWar.Active;
            return instance == null || f == null || f.IsVisibleTo(instance.LocalTeam, pos);
        }

        /// <summary>Hides a new enemy unit at once if it is out of sight, so it is never drawn for a frame before the next refresh.</summary>
        public static void HideIfUnseen(Unit u)
        {
            if (instance == null || FogOfWar.Active == null || u == null || u.Team == instance.LocalTeam) return;
            if (!ShownToLocal(u)) SetLayer(u.transform, HiddenLayer);
        }

        /// <summary>Health bars only for units in sight right now, never for remembered ones.</summary>
        public static bool BarAllowed(Unit u)
        {
            if (u == null) return false;
            var f = FogOfWar.Active;
            return instance == null || f == null || f.IsUnitVisibleTo(instance.LocalTeam, u);
        }

        void Apply()
        {
            PaintSheet();
            var all = UnitRegistry.All;
            for (int i = 0; i < all.Count; i++)
            {
                var u = all[i];
                if (u == null || u.Team == LocalTeam) continue;
                bool hide = !ShownToLocal(u);
                hidden.TryGetValue(u, out bool was);
                if (hide == was && hidden.ContainsKey(u)) continue;
                hidden[u] = hide;
                SetLayer(u.transform, hide ? HiddenLayer : 0);
            }
            stale.Clear();
            foreach (var kv in hidden) if (kv.Key == null) stale.Add(kv.Key);
            foreach (var k in stale) hidden.Remove(k);

            // Mineral patches are scenery: drawn once the area has been explored.
            var grid = fog.Grid(LocalTeam);
            foreach (var m in MineralField.All)
            {
                if (m == null) continue;
                int layer = grid.IsExplored(m.transform.position) ? 0 : HiddenLayer;
                if (m.gameObject.layer != layer) SetLayer(m.transform, layer);
            }
        }

        void PaintSheet()
        {
            var g = fog.Grid(LocalTeam);
            if (FogTexture == null || FogTexture.width != g.Width || FogTexture.height != g.Height) BuildSheet(g);
            for (int z = 0; z < g.Height; z++)
                for (int x = 0; x < g.Width; x++)
                {
                    var s = g.Get(x, z);
                    pixels[z * g.Width + x] = s == FogState.Visible ? Clear : s == FogState.Explored ? Explored : Unseen;
                }
            FogTexture.SetPixels32(pixels);
            FogTexture.Apply(false);
        }

        void BuildSheet(FogGrid g)
        {
            if (FogTexture != null) Destroy(FogTexture);
            FogTexture = new Texture2D(g.Width, g.Height, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                name = "Fog",
            };
            pixels = new Color32[g.Width * g.Height];
            if (sheet == null)
            {
                sheet = GameObject.CreatePrimitive(PrimitiveType.Quad);
                sheet.name = "FogSheet";
                Destroy(sheet.GetComponent<Collider>());
                sheetMat = new Material(Shader.Find("Sprites/Default")) { name = "Fog" };
                var r = sheet.GetComponent<Renderer>();
                r.sharedMaterial = sheetMat;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
            }
            sheetMat.mainTexture = FogTexture;
            // The grid may be a little larger than the map when the size is not a multiple of the cell.
            float w = g.Width * g.CellSize, h = g.Height * g.CellSize;
            sheet.transform.SetPositionAndRotation(
                new Vector3(g.Map.xMin + w * 0.5f, SheetHeight, g.Map.yMin + h * 0.5f), Quaternion.Euler(90f, 0f, 0f));
            sheet.transform.localScale = new Vector3(w, h, 1f);
        }

        static void SetLayer(Transform t, int layer)
        {
            t.gameObject.layer = layer;
            for (int i = 0; i < t.childCount; i++) SetLayer(t.GetChild(i), layer);
        }
    }
}
