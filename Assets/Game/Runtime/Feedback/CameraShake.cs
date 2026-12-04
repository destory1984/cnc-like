using UnityEngine;

namespace Game
{
    /// <summary>Shakes the camera for big events near the view. Overlaps keep the stronger shake.</summary>
    [RequireComponent(typeof(Camera))]
    public class CameraShake : MonoBehaviour
    {
        public float maxDistance = 40f;

        RtsCameraController rts;
        float amplitude;
        float duration;
        float left;

        public float CurrentAmplitude => left > 0f ? amplitude * (left / duration) : 0f;

        void Awake() => rts = GetComponent<RtsCameraController>();
        void OnEnable() => ImpactEffects.Played += OnPlayed;
        void OnDisable() => ImpactEffects.Played -= OnPlayed;

        void OnPlayed(ImpactSize size, Vector3 pos)
        {
            var prof = FeedbackConfig.Active.Get(size);
            if (prof.shakeAmplitude <= 0f) return;
            Vector3 center = rts != null ? rts.Focus : transform.position;
            if (TargetSelector.FlatDistance(center, pos) > maxDistance) return;
            if (prof.shakeAmplitude >= CurrentAmplitude)
            {
                amplitude = prof.shakeAmplitude;
                duration = Mathf.Max(0.01f, prof.shakeSeconds);
                left = duration;
            }
        }

        void LateUpdate()
        {
            if (left <= 0f) { if (rts != null) rts.SetShakeOffset(Vector3.zero); return; }
            float a = CurrentAmplitude;
            left -= Time.unscaledDeltaTime;
            if (rts != null) rts.SetShakeOffset(Random.insideUnitSphere * a);
        }
    }
}
