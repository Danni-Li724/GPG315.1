using UnityEngine;

namespace SoloCamera
{
    /// <summary>
    /// both axes treated the same, with a round dead zone so moving diagonally feels even, and look-ahead in whatever direction the player moves.
    /// good for top-down sections, overworld maps or swimming bits in a platformer.
    /// </summary>
    [CreateAssetMenu(menuName = "SoloCam/Behaviours/Top Down", fileName = "TopDown_Default")]
    public class TopDownBehaviour : CamBehaviour
    {
        [SerializeField] Vector2 offset;
        [SerializeField, Min(0f)] float smoothing = 0.15f;
        [SerializeField, Min(0f)] float deadZoneRadius = 1f;
        [SerializeField, Min(0f)] float lookAheadDistance = 1.5f;
        [SerializeField, Min(0f)] float lookAheadSmoothing = 0.3f;

        public override Vector2 Evaluate(CamContext context, CamRuntime runtime)
        {
            var deltaTime = context.deltaTime;

            // round dead zone: only the distance past the radius moves the focus, in whichever direction the player went
            var toTarget = context.targetPosition - runtime.focus;
            var distance = toTarget.magnitude;

            if (distance > deadZoneRadius)
                runtime.focus += toTarget * ((distance - deadZoneRadius) / distance);

            var wantedAhead = context.targetVelocity.sqrMagnitude > 0.01f ? context.targetVelocity.normalized * lookAheadDistance : Vector2.zero;
            runtime.lookAheadVector = SoloCamMath.SmoothDamp(runtime.lookAheadVector, wantedAhead, ref runtime.lookAheadVectorVelocity, lookAheadSmoothing, deltaTime);

            var desired = runtime.focus + offset + runtime.lookAheadVector;
            return SoloCamMath.SmoothDamp(runtime.position, desired, ref runtime.smoothVelocity, smoothing, deltaTime);
        }

        public override Vector2 PreviewPosition(Transform stateTransform, Transform target)
        {
            return base.PreviewPosition(stateTransform, target) + offset;
        }

        // gizmos don't have a circle, so here I draw one out of short lines
        public override void DrawGizmos(Transform stateTransform, CamRuntime runtime)
        {
            const int segments = 32;
            Gizmos.color = new Color(0.47f, 0.86f, 0.55f, 1f);

            var previous = runtime.focus + new Vector2(deadZoneRadius, 0f);

            for (var i = 1; i <= segments; i++)
            {
                var angle = i / (float)segments * Mathf.PI * 2f;
                var next = runtime.focus + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * deadZoneRadius;
                Gizmos.DrawLine(previous, next);
                previous = next;
            }

            Gizmos.color = new Color(1f, 0.63f, 0.38f, 1f);
            Gizmos.DrawLine(runtime.focus, runtime.focus + runtime.lookAheadVector);
        }
    }
}