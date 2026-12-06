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

        public static bool Verdict(bool matchFound, MatchOutcome outcome, int buildings0, int buildings1, int errors) =>
            matchFound && outcome == MatchOutcome.Ongoing && buildings0 > 0 && buildings1 > 0 && errors == 0;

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
            bool ok = Verdict(match != null, match != null ? match.Outcome : MatchOutcome.Ongoing, MatchController.Count(0), MatchController.Count(1), errors);
            Debug.Log($"[smoke] {(ok ? "ok" : "FAILED")} after {elapsed:0} s");
            enabled = false;
            Application.Quit(ok ? 0 : 1);
        }
    }
}
