using UnityEngine;

namespace SoloCamera
{
    public enum Ease
    {
        Linear,
        EaseIn,
        EaseOut,
        EaseInOut
    }

    /// <summary>
    /// the little bits of maths every camera script shares: easing curves, smoothing and the dead zone.
    /// keeping them here means follow, fixed and later side scroll/top down all move and blend the same way.
    /// </summary>
    public static class SoloCamMath
    {
        // turns a straight 0..1 progress into a curved one, used for every blend so switches start and stop gently
        public static float Evaluate(Ease ease, float t)
        {
            t = Mathf.Clamp01(t);

            return ease switch
            {
                Ease.EaseIn => t * t,
                Ease.EaseOut => 1f - (1f - t) * (1f - t),
                Ease.EaseInOut => t * t * (3f - 2f * t),
                _ => t
            };
        }

        // unity's SmoothDamp with two guards: 0 smoothing means snap straight there, and 0 delta time (paused) means don't move
        public static Vector2 SmoothDamp(Vector2 current, Vector2 target, ref Vector2 velocity, float smoothTime, float deltaTime)
        {
            if (deltaTime <= 0f)
                return current;

            if (smoothTime <= 0f)
            {
                velocity = Vector2.zero;
                return target;
            }

            return Vector2.SmoothDamp(current, target, ref velocity, smoothTime, Mathf.Infinity, deltaTime);
        }

        public static float SmoothDamp(float current, float target, ref float velocity, float smoothTime, float deltaTime)
        {
            if (deltaTime <= 0f)
                return current;

            if (smoothTime <= 0f)
            {
                velocity = 0f;
                return target;
            }

            return Mathf.SmoothDamp(current, target, ref velocity, smoothTime, Mathf.Infinity, deltaTime);
        }

        // the box the player can move around in without the camera reacting.
        // here I only shift the centre by however far the target pushed past an edge, so small movements inside the box are ignored
        public static Vector2 DeadZone(Vector2 centre, Vector2 target, Vector2 size)
        {
            var half = size * 0.5f;
            var result = centre;

            var dx = target.x - centre.x;
            if (dx > half.x)
                result.x += dx - half.x;
            else if (dx < -half.x)
                result.x += dx + half.x;

            var dy = target.y - centre.y;
            if (dy > half.y)
                result.y += dy - half.y;
            else if (dy < -half.y)
                result.y += dy + half.y;

            return result;
        }
    }
}