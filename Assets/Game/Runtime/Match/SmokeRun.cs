using System;
using System.Globalization;
using UnityEngine;

namespace Game
{
    /// <summary>
    /// Started with "-smoke N", the built game checks that a match runs for N seconds with both sides standing,
    /// logs one line a second and quits with exit code 0 (ok) or 1. Without the argument it does nothing.
    /// </summary>
    public class SmokeRun : MonoBehaviour
    {
        float seconds;
        float elapsed;
        float nextLog;
        int frames;

        public static float ParseSeconds(string[] args)
        {
            for (int i = 0; i + 1 < args.Length; i++)
                if (args[i] == "-smoke" && float.TryParse(args[i + 1], NumberStyles.Float, CultureInfo.InvariantCulture, out var s) && s > 0f)
                    return s;
            return 0f;
        }

        /// <summary>The PNG path after "-shot": the run then also renders one frame and judges it.</summary>
        public static string ParseShot(string[] args)
        {
            for (int i = 0; i + 1 < args.Length; i++)
                if (args[i] == "-shot" && !string.IsNullOrEmpty(args[i + 1])) return args[i + 1];
            return null;
        }

        public static bool Verdict(bool matchFound, MatchOutcome outcome, int buildings0, int buildings1, int errors) =>
            matchFound && outcome == MatchOutcome.Ongoing && buildings0 > 0 && buildings1 > 0 && errors == 0;

        /// <summary>
        /// The end of a run: takes the shot first (if any), then reads the error count, so an error the render logs
        /// fails the run too.
        /// </summary>
        public static bool Conclude(bool matchFound, MatchOutcome outcome, int buildings0, int buildings1,
            Func<string> takeShot, Func<int> errorCount)
        {
            string problem = takeShot?.Invoke();
            return problem == null && Verdict(matchFound, outcome, buildings0, buildings1, errorCount());
        }

        /// <summary>Exceptions and errors logged since the game started, counted only in a smoke run.</summary>
        static int errors;

        // Before the scene loads, so an exception in another script's Awake (the first build's null shader) is counted.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void CountErrors()
        {
            errors = 0;
            if (ParseSeconds(Environment.GetCommandLineArgs()) <= 0f) return;
            Application.logMessageReceived -= OnLog;
            Application.logMessageReceived += OnLog;
        }

        static void OnLog(string message, string stack, LogType type)
        {
            if (type == LogType.Exception || type == LogType.Error || type == LogType.Assert) errors++;
        }

        void Start()
        {
            seconds = ParseSeconds(Environment.GetCommandLineArgs());
            if (seconds <= 0f) enabled = false;
        }

        void Update()
        {
            elapsed += Time.unscaledDeltaTime;
            frames++;
            if (elapsed >= nextLog)
            {
                nextLog += 1f;
                var m = MatchController.Active;
                Debug.Log(string.Format(CultureInfo.InvariantCulture,
                    "[smoke] t={0:0} outcome={1} buildings={2}/{3} units={4} errors={6} fps={5:0}",
                    elapsed, m != null ? m.Outcome.ToString() : "none", MatchController.Count(0), MatchController.Count(1),
                    UnitRegistry.All.Count, frames / Mathf.Max(elapsed, 0.001f), errors));
            }
            if (elapsed < seconds) return;
            var match = MatchController.Active;
            string shot = ParseShot(Environment.GetCommandLineArgs());
            Func<string> takeShot = null;
            if (shot != null)
                takeShot = () =>
                {
                    string problem;
                    // A bad path must fail the run with a reason, not throw out of Update and leave the game running.
                    try { problem = TakeShot(shot); }
                    catch (Exception e) { problem = e.GetType().Name + ": " + e.Message; }
                    Debug.Log($"[smoke] shot {shot}: {problem ?? "ok"}");
                    return problem;
                };
            bool ok = Conclude(match != null, match != null ? match.Outcome : MatchOutcome.Ongoing,
                MatchController.Count(0), MatchController.Count(1), takeShot, () => errors);
            Debug.Log($"[smoke] {(ok ? "ok" : "FAILED")} after {elapsed:0} s");
            enabled = false;
            Application.Quit(ok ? 0 : 1);
        }

        /// <summary>Renders the game camera into a 1280x720 PNG at <paramref name="path"/>; null if the picture looks drawn.</summary>
        static string TakeShot(string path)
        {
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) return "no graphics device";
            var cam = Camera.main;
            if (cam == null) return "no main camera";
            var rt = new RenderTexture(1280, 720, 24);
            var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            var oldTarget = cam.targetTexture;
            var oldActive = RenderTexture.active;
            try
            {
                cam.targetTexture = rt;
                cam.Render();
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
                tex.Apply();
                System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
                return ShotCheck.Judge(tex.GetPixels32());
            }
            finally
            {
                cam.targetTexture = oldTarget;
                RenderTexture.active = oldActive;
                Destroy(tex);
                rt.Release();
                Destroy(rt);
            }
        }
    }
}
