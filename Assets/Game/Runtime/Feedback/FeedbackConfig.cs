using System;
using UnityEngine;

namespace Game
{
    [Serializable]
    public struct ImpactProfile
    {
        public float scale;
        public int particles;
        public float shakeAmplitude;
        public float shakeSeconds;

        public ImpactProfile(float scale, int particles, float shakeAmplitude, float shakeSeconds)
        {
            this.scale = scale; this.particles = particles;
            this.shakeAmplitude = shakeAmplitude; this.shakeSeconds = shakeSeconds;
        }
    }

    /// <summary>Effect strength per event size. Only Large events shake the camera.</summary>
    [CreateAssetMenu(menuName = "Game/Feedback Config")]
    public class FeedbackConfig : ScriptableObject
    {
        public ImpactProfile small = new ImpactProfile(0.4f, 6, 0f, 0f);
        public ImpactProfile medium = new ImpactProfile(1.0f, 18, 0f, 0f);
        public ImpactProfile large = new ImpactProfile(2.2f, 45, 0.35f, 0.25f);
        public float hitFlashSeconds = 0.08f;

        static FeedbackConfig active;

        /// <summary>Set by the scene; falls back to default values.</summary>
        public static FeedbackConfig Active
        {
            get => active != null ? active : (active = CreateInstance<FeedbackConfig>());
            set => active = value;
        }

        public ImpactProfile Get(ImpactSize s) => s switch
        {
            ImpactSize.Small => small,
            ImpactSize.Medium => medium,
            _ => large,
        };
    }
}
