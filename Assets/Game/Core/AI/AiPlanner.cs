using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game
{
    /// <summary>What the AI owns right now. Count(id) covers buildings complete or rising.</summary>
    public struct AiBaseView
    {
        public int Credits, PowerProduced, PowerConsumed, Harvesters;
        /// <summary>Drones alive or queued.</summary>
        public int Drones;
        public Func<string, int> Count;
    }

    /// <summary>Enemy units the AI has seen recently, by broad class.</summary>
    public struct AiThreat
    {
        public int Infantry, Armor, Air;
    }

    /// <summary>The AI's choices: what to build next, what to produce, when to attack, where to put things.</summary>
    public static class AiPlanner
    {
        static readonly string[] Mix = { "rifle", "rifle", "tank", "at_inf", "arty", "rifle", "tank", "heli", "drone" };

        public static string NextBuilding(AiBaseView v)
        {
            if (v.PowerProduced - v.PowerConsumed < AiTuning.MinPowerMargin && v.Count("power") < AiTuning.MaxPowerPlants) return "power";
            if (v.Count("refinery") == 0) return "refinery";
            if (v.Count("barracks") == 0) return "barracks";
            if (v.Count("factory") == 0) return "factory";
            if (v.Count("refinery") < 2 && v.Credits >= 1500) return "refinery";
            if (v.Count("airfield") == 0) return "airfield";
            if (v.Count("tower") < 2) return "tower";
            if (v.Count("barracks") < 2) return "barracks";
            return null;
        }

        public static string NextUnit(AiBaseView v, AiThreat seen, int armySize)
        {
            int harvesterCap = Mathf.Min(2 * v.Count("refinery"), AiTuning.MaxHarvesters);
            if (v.Harvesters < harvesterCap && Producible(v, "harvester")) return "harvester";
            if (seen.Air > 0 && armySize % 4 == 3 && Producible(v, "aa")) return "aa";
            if (seen.Armor > 0 && seen.Armor >= seen.Infantry)
            {
                string counter = armySize % 2 == 0 ? "at_inf" : "tank";
                if (Producible(v, counter)) return counter;
            }
            for (int k = 0; k < Mix.Length; k++)
            {
                var id = Mix[(armySize + k) % Mix.Length];
                if (Producible(v, id)) return id;
            }
            return null;
        }

        static bool Producible(AiBaseView v, string id)
        {
            switch (id)
            {
                case "rifle": case "at_inf": return v.Count("barracks") > 0;
                case "drone": return v.Count("airfield") > 0 && v.Drones < AiTuning.MaxDrones;
                case "heli": return v.Count("airfield") > 0;
                default: return v.Count("factory") > 0;
            }
        }

        /// <summary>Money held back so the AI can always replace its last harvester; without one it can never earn again.</summary>
        public static int HarvesterReserve(AiBaseView v, int harvesterCost) =>
            v.Count("refinery") > 0 && v.Harvesters <= AiTuning.MinHarvesters ? harvesterCost : 0;

        /// <param name="stalledFor">Seconds since the army at home last grew.</param>
        public static bool ShouldAttack(float time, int armySize, int wave, float stalledFor = 0f) =>
            time >= AiTuning.FirstAttackTime
            && (armySize >= Mathf.Min(AiTuning.FirstWave + wave * AiTuning.WaveGrowth, AiTuning.MaxWave)
                || (armySize >= AiTuning.MinRaid && stalledFor >= AiTuning.StallAttackSeconds));

        /// <summary>Candidate building spots, ring by ring outward, each ring starting toward the map centre.</summary>
        public static IEnumerable<Vector3> Spots(Vector3 basePos, Vector3 towardCenter)
        {
            towardCenter.y = 0f;
            float start = towardCenter.sqrMagnitude > 0.0001f ? Mathf.Atan2(towardCenter.z, towardCenter.x) : 0f;
            for (int r = 1; r <= AiTuning.SpotRings; r++)
            {
                float radius = r * AiTuning.SpotRingStep;
                for (int i = 0; i < AiTuning.SpotsPerRing; i++)
                {
                    // Alternate either side of the centre line: 0, +1, -1, +2, -2 ...
                    int k = (i + 1) / 2 * (i % 2 == 1 ? 1 : -1);
                    float a = start + k * Mathf.PI * 2f / AiTuning.SpotsPerRing;
                    yield return basePos + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * radius;
                }
            }
        }
    }
}
