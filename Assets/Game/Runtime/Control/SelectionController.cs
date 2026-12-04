using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Game
{
    /// <summary>Click / box selection of the local team's units, Shift to add, Ctrl+number groups.</summary>
    public class SelectionController : MonoBehaviour
    {
        public int LocalTeam = 0;
        public Camera cam;

        public SelectionSet<Unit> Selection { get; } = new SelectionSet<Unit>(u => !IsAlive(u));

        readonly Dictionary<Unit, GameObject> rings = new Dictionary<Unit, GameObject>();
        Vector2 dragStart;
        bool dragging;
        Texture2D boxTex;

        // The Input System enum orders the number row as Digit1..Digit9, Digit0, so map explicitly.
        static readonly Key[] DigitKeys =
            { Key.Digit0, Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5, Key.Digit6, Key.Digit7, Key.Digit8, Key.Digit9 };
        static readonly Key[] NumpadKeys =
            { Key.Numpad0, Key.Numpad1, Key.Numpad2, Key.Numpad3, Key.Numpad4, Key.Numpad5, Key.Numpad6, Key.Numpad7, Key.Numpad8, Key.Numpad9 };
        static readonly Dictionary<int, Material> RingMaterials = new Dictionary<int, Material>();

        public static Key DigitKey(int slot) => DigitKeys[slot];
        public static Key NumpadKey(int slot) => NumpadKeys[slot];

        public static bool IsSelectable(Unit u, int localTeam) => IsAlive(u) && u.Team == localTeam;

        static bool IsAlive(Unit u) => u != null && u.Health != null && !u.Health.IsDead;

        /// <summary>Keeps only the selected units that match.</summary>
        public void SelectOnly(System.Func<Unit, bool> keep)
        {
            var next = new List<Unit>();
            foreach (var u in Selection.Items) if (u != null && keep(u)) next.Add(u);
            Selection.Replace(next);
        }

        void Awake()
        {
            if (cam == null) cam = Camera.main;
            Selection.Changed += RefreshRings;
            boxTex = Texture2D.whiteTexture;
        }

        void Update()
        {
            Selection.RemoveDead(u => !IsAlive(u));
            var mouse = Mouse.current;
            var kb = Keyboard.current;
            if (mouse == null || cam == null) return;

            bool shift = kb != null && kb.shiftKey.isPressed;
            if (mouse.leftButton.wasPressedThisFrame && !InputGate.BlocksWorld(mouse.position.ReadValue()))
            {
                dragStart = mouse.position.ReadValue();
                dragging = true;
            }
            if (dragging && mouse.leftButton.wasReleasedThisFrame)
            {
                dragging = false;
                Vector2 end = mouse.position.ReadValue();
                if (ScreenRect.IsClick(dragStart, end)) ClickSelect(end, shift);
                else BoxSelect(ScreenRect.FromCorners(dragStart, end), shift);
            }
            if (kb != null) HandleGroups(kb);
        }

        void ClickSelect(Vector2 screen, bool shift)
        {
            Unit hit = null;
            if (InputGate.RaycastWorld(cam.ScreenPointToRay(screen), out var info))
                hit = info.collider.GetComponentInParent<Unit>();
            if (!IsSelectable(hit, LocalTeam))
            {
                if (!shift) Selection.Clear();
                return;
            }
            if (shift) Selection.Toggle(hit);
            else Selection.Replace(new[] { hit });
        }

        void BoxSelect(Rect box, bool shift)
        {
            var picked = new List<Unit>();
            foreach (var u in UnitRegistry.All)
            {
                if (!IsSelectable(u, LocalTeam) || u.IsBuilding) continue;
                Vector3 sp = cam.WorldToScreenPoint(u.AimPoint);
                if (sp.z > 0 && box.Contains(new Vector2(sp.x, sp.y))) picked.Add(u);
            }
            if (shift) Selection.Add(picked);
            else Selection.Replace(picked);
        }

        void HandleGroups(Keyboard kb)
        {
            bool ctrl = kb.ctrlKey.isPressed;
            for (int i = 0; i < SelectionSet<Unit>.GroupCount; i++)
            {
                if (!kb[DigitKey(i)].wasPressedThisFrame && !kb[NumpadKey(i)].wasPressedThisFrame) continue;
                if (ctrl) Selection.SaveGroup(i);
                else Selection.RecallGroup(i);
            }
        }

        void RefreshRings()
        {
            var keep = new HashSet<Unit>(Selection.Items);
            var drop = new List<Unit>();
            foreach (var kv in rings)
                if (!keep.Contains(kv.Key))
                {
                    if (kv.Value != null) Destroy(kv.Value);
                    if (kv.Key != null) kv.Key.Selected = false;
                    drop.Add(kv.Key);
                }
            foreach (var u in drop) rings.Remove(u);
            foreach (var u in Selection.Items)
            {
                u.Selected = true;
                if (!rings.ContainsKey(u)) rings[u] = MakeRing(u);
            }
        }

        GameObject MakeRing(Unit u)
        {
            var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ring.name = "SelectionRing";
            Destroy(ring.GetComponent<Collider>());
            float r = Mathf.Max(u.Def.size.x, u.Def.size.z) * 1.4f;
            ring.transform.SetParent(u.transform, false);
            ring.transform.localPosition = new Vector3(0f, u.IsAir ? -u.Def.flyHeight + 0.05f : 0.05f, 0f);
            ring.transform.localScale = new Vector3(r, 0.01f, r);
            if (!RingMaterials.TryGetValue(u.Team, out var mat) || mat == null)
            {
                mat = new Material(PlaceholderVisualFactory.MaterialFor(u.Team)) { name = $"Ring{u.Team}" };
                mat.SetColor("_BaseColor", Color.Lerp(TeamColors.For(u.Team), Color.white, 0.5f));
                RingMaterials[u.Team] = mat;
            }
            ring.GetComponent<Renderer>().sharedMaterial = mat;
            return ring;
        }

        void OnGUI()
        {
            if (!dragging || Mouse.current == null) return;
            Vector2 a = dragStart, b = Mouse.current.position.ReadValue();
            if (ScreenRect.IsClick(a, b)) return;
            var r = ScreenRect.FromCorners(a, b);
            // GUI space has origin top-left.
            var gr = new Rect(r.xMin, Screen.height - r.yMax, r.width, r.height);
            GUI.color = new Color(0.3f, 1f, 0.4f, 0.15f);
            GUI.DrawTexture(gr, boxTex);
            GUI.color = new Color(0.3f, 1f, 0.4f, 0.9f);
            GUI.DrawTexture(new Rect(gr.xMin, gr.yMin, gr.width, 1), boxTex);
            GUI.DrawTexture(new Rect(gr.xMin, gr.yMax - 1, gr.width, 1), boxTex);
            GUI.DrawTexture(new Rect(gr.xMin, gr.yMin, 1, gr.height), boxTex);
            GUI.DrawTexture(new Rect(gr.xMax - 1, gr.yMin, 1, gr.height), boxTex);
            GUI.color = Color.white;
        }
    }
}
