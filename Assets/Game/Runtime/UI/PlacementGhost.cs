using UnityEngine;
using UnityEngine.InputSystem;

namespace Game
{
    /// <summary>Shows where a building would go: green when allowed, red with the reason otherwise.</summary>
    public class PlacementGhost : MonoBehaviour
    {
        public int LocalTeam = 0;
        public Camera cam;

        static readonly Color Good = new Color(0.3f, 1f, 0.4f);
        static readonly Color Bad = new Color(1f, 0.3f, 0.25f);

        BuildingDef def;
        GameObject box;
        Material mat;
        PlacementResult last;
        Vector3 spot;

        public BuildingDef Current => def;

        void Awake()
        {
            if (cam == null) cam = Camera.main;
        }

        void OnEnable() => InputGate.ModeStarted += OnModeStarted;
        void OnDisable() => InputGate.ModeStarted -= OnModeStarted;

        void OnModeStarted(object owner)
        {
            if (!ReferenceEquals(owner, this) && def != null) Cancel();
        }

        public void Begin(BuildingDef d)
        {
            Cancel();
            InputGate.StartMode(this);
            def = d;
            box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = "PlacementGhost";
            Destroy(box.GetComponent<Collider>());
            box.transform.localScale = new Vector3(d.size.x, Mathf.Max(0.3f, d.size.y * 0.5f), d.size.z);
            mat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            box.GetComponent<Renderer>().sharedMaterial = mat;
            box.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            InputGate.PlacementActive = true;
        }

        /// <summary>Tries to place the chosen building at the spot; plays the place or deny cue.</summary>
        public bool TryPlaceAt(Vector3 spot)
        {
            if (def == null) return false;
            if (Builder.TryPlace(LocalTeam, def, spot, out _))
            {
                UiSound.Play(UiCue.Place);
                Cancel();
                return true;
            }
            UiSound.Play(UiCue.Deny);
            return false;
        }

        public void Cancel()
        {
            def = null;
            if (box != null) Destroy(box);
            if (mat != null) Destroy(mat);
            box = null;
            InputGate.PlacementActive = false;
            // Script order between this and the world controllers is undefined, so block the rest of this frame too.
            InputGate.ConsumeClick();
        }

        void Update()
        {
            if (def == null) return;
            var mouse = Mouse.current;
            var kb = Keyboard.current;
            if (mouse == null || cam == null) return;
            if ((kb != null && kb.escapeKey.wasPressedThisFrame) || mouse.rightButton.wasPressedThisFrame) { Cancel(); return; }

            Vector2 mp = mouse.position.ReadValue();
            var ray = cam.ScreenPointToRay(mp);
            if (!new Plane(Vector3.up, Vector3.zero).Raycast(ray, out float t)) return;
            var p = ray.GetPoint(t);
            spot = new Vector3(Mathf.Round(p.x * 2f) / 2f, 0f, Mathf.Round(p.z * 2f) / 2f);
            last = Builder.CanPlace(LocalTeam, def, spot, previewForLocal: true);
            box.transform.position = spot + Vector3.up * box.transform.localScale.y * 0.5f;
            mat.SetColor("_BaseColor", last == PlacementResult.Ok ? Good : Bad);

            if (mouse.leftButton.wasPressedThisFrame && !InputGate.OverSidebar(mp) && !InputGate.OverPanels(mp))
            {
                TryPlaceAt(spot);
            }
        }

        void OnGUI()
        {
            if (def == null || last == PlacementResult.Ok || Mouse.current == null) return;
            Vector2 mp = Mouse.current.position.ReadValue();
            GUI.color = Bad;
            GUI.Label(new Rect(mp.x + 16, Screen.height - mp.y + 8, 260, 24), Reason(last));
            GUI.color = Color.white;
        }

        public static string Reason(PlacementResult r) => r switch
        {
            PlacementResult.OutOfMap => "Outside the map",
            PlacementResult.TooFar => "Too far from your base",
            PlacementResult.Overlap => "Overlaps a building",
            PlacementResult.Blocked => "Something is in the way",
            PlacementResult.NoHq => "Need a headquarters",
            PlacementResult.Busy => "Already building",
            PlacementResult.MissingRequirement => "Missing prerequisite",
            PlacementResult.NoMoney => "Not enough credits",
            _ => "",
        };
    }
}
