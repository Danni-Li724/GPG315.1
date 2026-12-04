using System.Collections.Generic;
using UnityEngine;

namespace SoloCamera
{
    /// <summary>
    /// plays shakes for the brain. several can run at once and they add together, so two hits in a row stack instead of the second one cutting the first off.
    /// it samples perlin noise by time rather than per frame, which is what keeps the shake looking the same at 30fps and 144fps (the ShakeTest exploration showed why).
    /// </summary>
    public class ShakeModule
    {
        class ActiveShake
        {
            public float amplitude;
            public float frequency;
            public float duration;
            public float rotationDegrees;
            public Vector2 axes;
            public AnimationCurve falloff;
            public float seed;
            public float timer;
        }

        readonly List<ActiveShake> active = new List<ActiveShake>();

        public int Count => active.Count;

        public void Add(ShakePreset preset)
        {
            if (preset == null)
                return;

            Add(preset.Amplitude, preset.Frequency, preset.Duration, preset.Axes, preset.RotationDegrees, preset.Falloff);
        }

        public void Add(float amplitude, float frequency, float duration, Vector2 axes, float rotationDegrees, AnimationCurve falloff)
        {
            if (amplitude <= 0f || duration <= 0f)
                return;

            // each shake gets its own random spot in the noise, otherwise two shakes started together would move in perfect sync
            active.Add(new ActiveShake
            {
                amplitude = amplitude,
                frequency = frequency,
                duration = duration,
                rotationDegrees = rotationDegrees,
                axes = axes,
                falloff = falloff,
                seed = Random.Range(0f, 1000f)
            });
        }

        public void StopAll()
        {
            active.Clear();
        }

        // returns this frame's offset and tilt from every running shake added up, finished ones get removed as it goes
        public Vector2 Tick(float deltaTime, out float roll)
        {
            var offset = Vector2.zero;
            roll = 0f;

            // backwards so removing a finished shake doesn't skip the next one in the list
            for (var i = active.Count - 1; i >= 0; i--)
            {
                var shake = active[i];
                shake.timer += deltaTime;

                if (shake.timer >= shake.duration)
                {
                    active.RemoveAt(i);
                    continue;
                }

                var fade = Falloff(shake.falloff, shake.timer / shake.duration);
                var strength = shake.amplitude * fade;
                var t = shake.timer * shake.frequency;

                // three different rows of noise so x, y and tilt all wobble independently
                offset.x += Noise(shake.seed, t) * shake.axes.x * strength;
                offset.y += Noise(shake.seed + 100f, t) * shake.axes.y * strength;

                if (shake.rotationDegrees > 0f)
                    roll += Noise(shake.seed + 200f, t) * shake.rotationDegrees * fade;
            }

            return offset;
        }

        // unity's perlin noise is 0..1, this recentres it to -1..1 so the shake goes both ways
        static float Noise(float seed, float t)
        {
            return Mathf.PerlinNoise(seed, t) * 2f - 1f;
        }

        // falls back to a straight line if the curve is missing, which is what the quick SoloCam.Shake(strength, duration) uses
        static float Falloff(AnimationCurve curve, float progress)
        {
            if (curve == null || curve.length == 0)
                return 1f - progress;

            return Mathf.Max(0f, curve.Evaluate(progress));
        }
    }
}
