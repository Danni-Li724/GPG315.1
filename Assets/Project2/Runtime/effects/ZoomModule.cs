using UnityEngine;

namespace SoloCamera
{
    /// <summary>
    /// a zoom multiplier that sits on top of whatever size the live state wants: 1 is normal, 0.8 is zoomed in 20%, 1.3 is zoomed out.
    /// because it's separate from the states, switching states mid-zoom keeps the zoom instead of the two fighting.
    /// </summary>
    public class ZoomModule
    {
        float current = 1f;
        float from = 1f;
        float to = 1f;
        float timer;
        float duration;
        Ease ease = Ease.EaseInOut;

        public float Current => current;
        public float Target => to;

        public void SetTarget(float multiplier, float newDuration, Ease newEase)
        {
            from = current;
            to = Mathf.Clamp(multiplier, 0.1f, 10f);
            timer = 0f;
            duration = Mathf.Max(0f, newDuration);
            ease = newEase;

            // a duration of 0 means snap, so there's nothing to animate
            if (duration <= 0f)
                current = to;
        }

        public void Reset(float newDuration)
        {
            SetTarget(1f, newDuration, Ease.EaseInOut);
        }

        public float Tick(float deltaTime)
        {
            if (timer < duration)
            {
                timer += deltaTime;
                current = Mathf.Lerp(from, to, SoloCamMath.Evaluate(ease, timer / duration));
            }

            return current;
        }
    }
}