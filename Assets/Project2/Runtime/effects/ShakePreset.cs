using UnityEngine;

namespace SoloCamera
{
    /// <summary>
    /// a reusable shake like "Shake_HeavyHit" or "Shake_Explosion", made from the create menu or the setup window's Create Default Presets.
    /// game code passes one to SoloCam.Shake, and the brain's ShakeModule plays it.
    /// </summary>
    [CreateAssetMenu(menuName = "SoloCam/Shake Preset", fileName = "Shake_New")]
    public class ShakePreset : ScriptableObject
    {
        [Tooltip("how far the camera moves at the start of the shake, in world units")]
        [SerializeField, Min(0f)] float amplitude = 0.3f;

        [Tooltip("how fast it wobbles, higher feels sharper and more violent")]
        [SerializeField, Min(0f)] float frequency = 20f;

        [SerializeField, Min(0.01f)] float duration = 0.35f;

        [Tooltip("how strong the shake is over its lifetime, left side is the start, right side is the end")]
        [SerializeField] AnimationCurve falloff = AnimationCurve.EaseInOut(0f, 1f, 1f, 0f);

        [Tooltip("x and y strength, e.g. (0, 1) for a vertical-only stomp")]
        [SerializeField] Vector2 axes = Vector2.one;

        [Tooltip("a little camera tilt on top, 0 turns it off")]
        [SerializeField, Range(0f, 15f)] float rotationDegrees;

        public float Amplitude => amplitude;
        public float Frequency => frequency;
        public float Duration => duration;
        public AnimationCurve Falloff => falloff;
        public Vector2 Axes => axes;
        public float RotationDegrees => rotationDegrees;

        // only used by the setup service to fill in the default presets it creates
        public void Configure(float newAmplitude, float newFrequency, float newDuration, float newRotationDegrees)
        {
            amplitude = newAmplitude;
            frequency = newFrequency;
            duration = newDuration;
            rotationDegrees = newRotationDegrees;
        }
    }
}