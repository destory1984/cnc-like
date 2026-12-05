using System.Collections.Generic;
using UnityEngine;

namespace Game
{
    /// <summary>
    /// Functional right-hand command bar (IMGUI): credits, power, build and unit buttons with queues.
    /// Plan 3 replaces the look; the behaviour and entry points stay.
    /// </summary>
    public class Sidebar : MonoBehaviour
    {
        public const float Width = 220f;
        const float RollSeconds = 0.4f;
        const float FlashSeconds = 0.3f;
        const float PressSeconds = 0.1f;
        const float DenySeconds = 0.15f;

        public int LocalTeam = 0;
        public PlacementGhost ghost;
        public BuildingDef[] buildings;
        public UnitDef[] infantry;
        public UnitDef[] vehicles;
        public UnitDef[] air;

        static readonly string[] TabNames = { "Build", "Infantry", "Vehicles", "Air" };

        int tab;
        float shownCredits;
        float rollFrom;
        float rollT = 1f;
        float flashLeft;
        readonly Dictionary<Object, float> pressedAt = new Dictionary<Object, float>();
        readonly Dictionary<Object, float> deniedAt = new Dictionary<Object, float>();
        GUIStyle label, small, button;

        void OnEnable()
        {
            InputGate.SidebarWidth = Width;
            Harvester.Delivered += OnDelivered;
        }

        void OnDisable()
        {
            InputGate.SidebarWidth = 0f;
            Harvester.Delivered -= OnDelivered;
        }

        void OnDelivered(int team, int amount, Vector3 pos)
        {
            if (team != LocalTeam) return;
            flashLeft = FlashSeconds;
            UiSound.Play(UiCue.Coin);
            FloatingText.Spawn($"+{amount}", pos + Vector3.up * 4f, new Color(1f, 0.85f, 0.2f));
        }

        void Update()
        {
            int credits = TeamState.Get(LocalTeam).Wallet.Credits;
            if (Mathf.Abs(credits - TargetCredits) > 0.5f) { rollFrom = shownCredits; rollT = 0f; TargetCredits = credits; }
            rollT = Mathf.Min(1f, rollT + Time.unscaledDeltaTime / RollSeconds);
            shownCredits = Mathf.Lerp(rollFrom, TargetCredits, rollT);
            flashLeft -= Time.unscaledDeltaTime;
        }

        float TargetCredits { get; set; }

        void OnGUI()
        {
            // After the match no more building or production orders.
            GUI.enabled = !InputGate.MatchOver;
            EnsureStyles();
            float x = Screen.width - Width;
            GUI.color = new Color(0.08f, 0.09f, 0.1f, 0.92f);
            GUI.DrawTexture(new Rect(x, 0, Width, Screen.height), Texture2D.whiteTexture);
            GUI.color = Color.white;

            float y = 10f;
            var state = TeamState.Get(LocalTeam);
            GUI.color = flashLeft > 0f ? new Color(1f, 0.85f, 0.2f) : Color.white;
            GUI.Label(new Rect(x + 12, y, Width - 24, 28), $"$ {Mathf.RoundToInt(shownCredits)}", label);
            GUI.color = Color.white;
            y += 32f;

            DrawPower(new Rect(x + 12, y, Width - 24, 14), state.Power);
            y += 24f;

            for (int i = 0; i < TabNames.Length; i++)
            {
                var r = new Rect(x + 8 + i * 51, y, 49, 24);
                if (Clicked(r, 0)) { tab = i; UiSound.Play(UiCue.Click); }
                DrawButton(r, TabNames[i], tab == i, true, 0f, false);
            }
            y += 32f;

            if (tab == 0) DrawBuildings(x, y, state);
            else DrawUnits(x, y, tab == 1 ? infantry : tab == 2 ? vehicles : air);
        }

        void DrawPower(Rect r, PowerGrid p)
        {
            GUI.color = new Color(0.2f, 0.2f, 0.2f);
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            float max = Mathf.Max(1, Mathf.Max(p.Produced, p.Consumed));
            GUI.color = p.IsLow ? new Color(0.9f, 0.25f, 0.2f) : new Color(0.3f, 0.85f, 0.35f);
            GUI.DrawTexture(new Rect(r.x, r.y, r.width * p.Produced / max, r.height), Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.DrawTexture(new Rect(r.x + r.width * p.Consumed / max - 1, r.y - 2, 2, r.height + 4), Texture2D.whiteTexture);
            GUI.Label(new Rect(r.x, r.y + r.height, r.width, 16), $"Power {p.Produced} / use {p.Consumed}{(p.IsLow ? "  LOW" : "")}", small);
        }

        void DrawBuildings(float x, float y, TeamState state)
        {
            var site = Builder.ActiveSite(LocalTeam);
            foreach (var b in buildings)
            {
                if (b == null) continue;
                var r = new Rect(x + 8, y, Width - 16, 34);
                var can = Builder.CanStart(LocalTeam, b);
                bool building = site != null && site.Def == b;
                float progress = 0f;
                if (building)
                {
                    var cs = site.GetComponent<ConstructionSite>();
                    if (cs != null) progress = cs.Progress.Fraction;
                }
                if (Clicked(r, 0)) PressBuilding(b);
                if (building && Clicked(r, 1) && Builder.CancelSite(LocalTeam)) Accept(b);
                string text = $"{b.displayName}  ${b.cost}";
                if (building) text += "\n  right click: cancel";
                if (can == PlacementResult.MissingRequirement) text += "\n  needs " + Names(b.requires);
                else if (can == PlacementResult.Busy && !building) text += "\n  busy";
                DrawButton(r, text, ghost != null && ghost.Current == b, can == PlacementResult.Ok || building, progress, Pressed(b), IsDenied(b));
                y += 38f;
            }
        }

        void DrawUnits(float x, float y, UnitDef[] units)
        {
            if (units == null) return;
            foreach (var u in units)
            {
                if (u == null) continue;
                var r = new Rect(x + 8, y, Width - 16, 34);
                bool available = Production.Available(LocalTeam, u);
                var (queued, progress) = Production.Status(LocalTeam, u);
                if (Clicked(r, 0)) PressUnit(u);
                if (Clicked(r, 1) && Production.CancelLast(LocalTeam, u)) Accept(u);
                string text = $"{u.displayName}  ${u.cost}" + (queued > 0 ? $"   x{queued}" : "");
                DrawButton(r, text, false, available, progress, Pressed(u), IsDenied(u));
                y += 38f;
            }
            GUI.Label(new Rect(x + 8, y, Width - 16, 32), "Left click: queue\nRight click: cancel (refund)", small);
        }

        /// <summary>Left click on a building button: starts placement, or refuses with a red flash and a low tone.</summary>
        public bool PressBuilding(BuildingDef b)
        {
            if (b == null || Builder.CanStart(LocalTeam, b) != PlacementResult.Ok) { Deny(b); return false; }
            if (ghost != null) ghost.Begin(b);
            Accept(b);
            return true;
        }

        /// <summary>Left click on a unit button: queues it, or refuses with a red flash and a low tone.</summary>
        public bool PressUnit(UnitDef u)
        {
            if (u == null || !Production.Available(LocalTeam, u) || !Production.TryQueue(LocalTeam, u)) { Deny(u); return false; }
            Accept(u);
            return true;
        }

        public bool IsDenied(Object key) => key != null && deniedAt.TryGetValue(key, out var t) && Time.unscaledTime - t < DenySeconds;

        void Accept(Object key)
        {
            pressedAt[key] = Time.unscaledTime;
            UiSound.Play(UiCue.Click);
        }

        void Deny(Object key)
        {
            if (key != null) deniedAt[key] = Time.unscaledTime;
            UiSound.Play(UiCue.Deny);
        }

        bool Pressed(Object key) => pressedAt.TryGetValue(key, out var t) && Time.unscaledTime - t < PressSeconds;

        static string Names(BuildingDef[] defs)
        {
            var parts = new List<string>();
            if (defs != null) foreach (var d in defs) if (d != null) parts.Add(d.displayName);
            return string.Join(", ", parts);
        }

        static bool Clicked(Rect r, int mouseButton)
        {
            var e = Event.current;
            if (e.type != EventType.MouseDown || e.button != mouseButton || !r.Contains(e.mousePosition)) return false;
            e.Use();
            return true;
        }

        void DrawButton(Rect r, string text, bool active, bool enabled, float progress, bool pressed, bool denied = false)
        {
            Color bg = denied ? new Color(0.85f, 0.2f, 0.18f)
                : pressed ? new Color(1f, 0.85f, 0.3f)
                : active ? new Color(0.25f, 0.45f, 0.75f)
                : enabled ? new Color(0.22f, 0.25f, 0.28f) : new Color(0.14f, 0.15f, 0.16f);
            GUI.color = bg;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            if (progress > 0f)
            {
                GUI.color = new Color(0.3f, 0.85f, 0.35f, 0.5f);
                GUI.DrawTexture(new Rect(r.x, r.yMax - 4, r.width * progress, 4), Texture2D.whiteTexture);
            }
            GUI.color = enabled ? Color.white : new Color(0.55f, 0.55f, 0.55f);
            GUI.Label(new Rect(r.x + 8, r.y + 2, r.width - 12, r.height - 4), text, button);
            GUI.color = Color.white;
        }

        void EnsureStyles()
        {
            if (label != null) return;
            label = new GUIStyle(GUI.skin.label) { fontSize = 20, fontStyle = FontStyle.Bold };
            small = new GUIStyle(GUI.skin.label) { fontSize = 11 };
            button = new GUIStyle(GUI.skin.label) { fontSize = 13, alignment = TextAnchor.MiddleLeft };
        }
    }
}
