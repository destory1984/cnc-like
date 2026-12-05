using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace Game
{
    /// <summary>Bottom strip between the minimap and the sidebar: what is selected and how it is doing.</summary>
    public class InfoPanel : MonoBehaviour
    {
        const float Height = 120f;
        const float Gap = 8f;

        public SelectionController selection;

        GUIStyle title, body, chip;
        readonly List<UnitDef> defs = new List<UnitDef>();

        public Rect ScreenRect
        {
            get
            {
                float left = Minimap.Margin + Minimap.Size + Gap * 2f;
                float right = Screen.width - Sidebar.Width - Gap;
                return new Rect(left, Screen.height - Gap - Height, Mathf.Max(0f, right - left), Height);
            }
        }

        void Start()
        {
            if (selection == null) selection = FindAnyObjectByType<SelectionController>();
        }

        void Update() => InputGate.PanelRect = Count() > 0 ? ScreenRect : Rect.zero;

        void OnDestroy() => InputGate.PanelRect = Rect.zero;

        int Count() => selection != null ? selection.Selection.Items.Count : 0;

        /// <summary>Plain-text version of what the panel shows; empty when nothing is selected.</summary>
        public string Describe()
        {
            if (Count() == 0) return "";
            var items = selection.Selection.Items;
            if (items.Count == 1) return DescribeOne(items[0]);
            var sb = new StringBuilder();
            foreach (var (def, count) in Groups())
            {
                if (sb.Length > 0) sb.Append(", ");
                sb.Append(def.displayName).Append(" x").Append(count);
            }
            return sb.ToString();
        }

        List<(UnitDef def, int count)> Groups()
        {
            defs.Clear();
            foreach (var u in selection.Selection.Items) if (u != null) defs.Add(u.Def);
            return SelectionSummary.Group(defs);
        }

        static string DescribeOne(Unit u)
        {
            if (u == null || u.Def == null) return "";
            var sb = new StringBuilder();
            sb.Append(u.Def.displayName).Append("  HP ")
              .Append(Mathf.CeilToInt(u.Health.Current)).Append('/').Append(Mathf.CeilToInt(u.Health.Max));
            var h = u.GetComponent<Harvester>();
            if (h != null && u.Def is HarvesterDef hd) sb.Append("\nLoad ").Append(Mathf.FloorToInt(h.Load)).Append('/').Append(hd.capacity);
            var ammo = u.GetComponent<HeliAmmo>();
            if (ammo != null)
            {
                sb.Append("\nAmmo ").Append(ammo.Ammo).Append('/').Append(ammo.Max);
                if (ammo.State != RearmState.Ready) sb.Append("  (").Append(ammo.State).Append(')');
            }
            if (u.GetComponent<DroneStrike>() != null) sb.Append("\nX: strike (then click a target)");
            var site = u.GetComponent<ConstructionSite>();
            if (site != null) sb.Append("\nBuilding ").Append(Mathf.FloorToInt(site.Progress.Fraction * 100f)).Append('%');
            var p = u.GetComponent<Producer>();
            if (p != null && p.Queue.Items.Count > 0)
                sb.Append("\nQueue ").Append(p.Queue.Items.Count).Append("  (")
                  .Append(Mathf.FloorToInt(p.Queue.CurrentFraction * 100f)).Append("%)");
            return sb.ToString();
        }

        void OnGUI()
        {
            if (Count() == 0) return;
            EnsureStyles();
            var r = ScreenRect;
            GUI.color = new Color(0.08f, 0.09f, 0.1f, 0.88f);
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = Color.white;

            var items = selection.Selection.Items;
            if (items.Count == 1) DrawOne(r, items[0]);
            else DrawGroups(r);
        }

        void DrawOne(Rect r, Unit u)
        {
            if (u == null) return;
            GUI.Label(new Rect(r.x + 12, r.y + 8, r.width - 24, 24), u.Def.displayName, title);
            var bar = new Rect(r.x + 12, r.y + 38, Mathf.Min(260f, r.width - 24), 12);
            GUI.color = new Color(0.2f, 0.2f, 0.2f);
            GUI.DrawTexture(bar, Texture2D.whiteTexture);
            float f = u.Health.Fraction;
            GUI.color = Color.Lerp(new Color(0.9f, 0.25f, 0.2f), new Color(0.3f, 0.85f, 0.35f), f);
            GUI.DrawTexture(new Rect(bar.x, bar.y, bar.width * f, bar.height), Texture2D.whiteTexture);
            GUI.color = Color.white;
            var lines = DescribeOne(u);
            int cut = lines.IndexOf("  HP ");
            GUI.Label(new Rect(r.x + 12, r.y + 54, r.width - 24, r.height - 58), cut >= 0 ? lines.Substring(cut + 2) : lines, body);
        }

        void DrawGroups(Rect r)
        {
            float x = r.x + 10, y = r.y + 10;
            foreach (var (def, count) in Groups())
            {
                var chipRect = new Rect(x, y, 150, 30);
                if (chipRect.xMax > r.xMax - 8) { x = r.x + 10; y += 36; chipRect = new Rect(x, y, 150, 30); }
                if (chipRect.yMax > r.yMax) break;
                var e = Event.current;
                if (e.type == EventType.MouseDown && e.button == 0 && chipRect.Contains(e.mousePosition))
                {
                    var keep = def;
                    selection.SelectOnly(u => u.Def == keep);
                    e.Use();
                    return;
                }
                GUI.color = new Color(0.22f, 0.25f, 0.28f);
                GUI.DrawTexture(chipRect, Texture2D.whiteTexture);
                GUI.color = Color.white;
                GUI.Label(new Rect(chipRect.x + 8, chipRect.y, chipRect.width - 10, chipRect.height), $"{def.displayName}  x{count}", chip);
                x += 156;
            }
        }

        void EnsureStyles()
        {
            if (title != null) return;
            title = new GUIStyle(GUI.skin.label) { fontSize = 18, fontStyle = FontStyle.Bold };
            body = new GUIStyle(GUI.skin.label) { fontSize = 13 };
            chip = new GUIStyle(GUI.skin.label) { fontSize = 12, alignment = TextAnchor.MiddleLeft };
        }
    }
}
