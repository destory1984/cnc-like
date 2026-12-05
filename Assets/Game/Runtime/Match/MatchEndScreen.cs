using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Game
{
    /// <summary>
    /// Victory / defeat / draw overlay with the match's numbers and Play again / Quit.
    /// Runs on unscaled time because the battle behind it slows to a stop.
    /// </summary>
    public class MatchEndScreen : MonoBehaviour
    {
        const float FadeSeconds = 0.6f;
        const float BannerSeconds = 0.4f;
        const float PressSeconds = 0.12f;
        const float ButtonW = 180f, ButtonH = 44f;

        MatchController match;
        float shownAt = -1f;
        int pressed = -1; // 0 = play again, 1 = quit
        float pressedAt;
        GUIStyle banner, line, button;

        void OnEnable() => MatchController.Ended += OnEnded;
        void OnDisable() => MatchController.Ended -= OnEnded;

        MatchController Match => match != null ? match : (match = MatchController.Active != null ? MatchController.Active : FindAnyObjectByType<MatchController>());

        void OnEnded(MatchOutcome o)
        {
            shownAt = Time.unscaledTime;
            pressed = -1;
            UiSound.Play(o == MatchOutcome.Victory ? UiCue.Victory : o == MatchOutcome.Draw ? UiCue.Draw : UiCue.Defeat);
        }

        bool Visible => Match != null && Match.Outcome != MatchOutcome.Ongoing;

        static string Title(MatchOutcome o) => o == MatchOutcome.Victory ? "VICTORY" : o == MatchOutcome.Defeat ? "DEFEAT" : "DRAW";

        /// <summary>The text the screen shows; empty while the match is on.</summary>
        public string Describe()
        {
            if (!Visible) return "";
            var m = Match;
            var s = m.Stats;
            int me = m.localTeam, foe = m.enemyTeam;
            int secs = Mathf.FloorToInt(m.Elapsed);
            var sb = new StringBuilder();
            sb.Append(Title(m.Outcome)).Append('\n');
            sb.Append("Time ").Append((secs / 60).ToString("00")).Append(':').Append((secs % 60).ToString("00")).Append('\n');
            sb.Append("Units built  You ").Append(s.Built[me]).Append(" · Enemy ").Append(s.Built[foe]).Append('\n');
            sb.Append("Units lost  You ").Append(s.Lost[me]).Append(" · Enemy ").Append(s.Lost[foe]).Append('\n');
            // Buildings destroyed by each side = buildings the other side lost.
            sb.Append("Buildings destroyed  You ").Append(s.BuildingsLost[foe]).Append(" · Enemy ").Append(s.BuildingsLost[me]);
            return sb.ToString();
        }

        public void PressPlayAgain() => Press(0);
        public void PressQuit() => Press(1);

        void Press(int which)
        {
            if (pressed >= 0) return;
            pressed = which;
            pressedAt = Time.unscaledTime;
            UiSound.Play(UiCue.Click);
        }

        void Update()
        {
            if (pressed < 0 || Time.unscaledTime - pressedAt < PressSeconds) return;
            int which = pressed;
            pressed = -2; // acted; ignore further presses
            if (which == 0) PlayAgain();
            else Quit();
        }

        static void PlayAgain()
        {
            Time.timeScale = 1f;
            InputGate.MatchOver = false;
            InputGate.PlacementActive = false;
            InputGate.TargetingActive = false;
            TeamState.ResetAll();
            var scene = SceneManager.GetActiveScene();
            if (scene.buildIndex >= 0) SceneManager.LoadScene(scene.buildIndex);
            else SceneManager.LoadScene(scene.name);
        }

        static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        void OnGUI()
        {
            if (!Visible) return;
            GUI.depth = -100; // above the sidebar, minimap and info panel
            GUI.enabled = true; // the sidebar disables its own GUI after the match
            EnsureStyles();
            float age = shownAt >= 0f ? Time.unscaledTime - shownAt : 10f;
            var full = new Rect(0, 0, Screen.width, Screen.height);

            GUI.color = new Color(0f, 0f, 0f, 0.7f * Mathf.Clamp01(age / FadeSeconds));
            GUI.DrawTexture(full, Texture2D.whiteTexture);

            var outcome = Match.Outcome;
            var tint = outcome == MatchOutcome.Victory ? new Color(0.4f, 1f, 0.45f)
                : outcome == MatchOutcome.Defeat ? new Color(1f, 0.35f, 0.3f) : new Color(0.8f, 0.8f, 0.8f);
            float k = Mathf.Clamp01(age / BannerSeconds);
            float scale = Mathf.Lerp(1.6f, 1f, 1f - (1f - k) * (1f - k));
            var center = new Vector2(Screen.width * 0.5f, Screen.height * 0.32f);
            var saved = GUI.matrix;
            GUIUtility.ScaleAroundPivot(new Vector2(scale, scale), center);
            GUI.color = new Color(tint.r, tint.g, tint.b, k);
            GUI.Label(new Rect(center.x - 300, center.y - 50, 600, 100), Title(outcome), banner);
            GUI.matrix = saved;

            GUI.color = new Color(1f, 1f, 1f, Mathf.Clamp01((age - BannerSeconds) / 0.3f));
            var lines = Describe().Split('\n');
            float y = Screen.height * 0.32f + 70f;
            for (int i = 1; i < lines.Length; i++, y += 28f)
                GUI.Label(new Rect(center.x - 250, y, 500, 26), lines[i], line);

            y += 24f;
            DrawButton(new Rect(center.x - ButtonW - 10, y, ButtonW, ButtonH), "Play again", 0);
            DrawButton(new Rect(center.x + 10, y, ButtonW, ButtonH), "Quit", 1);
            GUI.color = Color.white;
        }

        void DrawButton(Rect r, string label, int id)
        {
            bool down = pressed == id;
            bool hover = r.Contains(Event.current.mousePosition);
            GUI.color = down ? new Color(0.12f, 0.14f, 0.16f) : hover ? new Color(0.32f, 0.36f, 0.4f) : new Color(0.22f, 0.25f, 0.28f);
            var drawn = down ? new Rect(r.x + 2, r.y + 2, r.width - 4, r.height - 4) : r;
            GUI.DrawTexture(drawn, Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(drawn, label, button);
            var e = Event.current;
            if (e.type == EventType.MouseDown && e.button == 0 && r.Contains(e.mousePosition))
            {
                Press(id);
                e.Use();
            }
        }

        void EnsureStyles()
        {
            if (banner != null) return;
            banner = new GUIStyle(GUI.skin.label) { fontSize = 64, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            line = new GUIStyle(GUI.skin.label) { fontSize = 18, alignment = TextAnchor.MiddleCenter };
            button = new GUIStyle(GUI.skin.label) { fontSize = 18, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
        }
    }
}
