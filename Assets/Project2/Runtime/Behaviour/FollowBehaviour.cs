using UnityEngine;

namespace SoloCamera
{
    /// <summary>
    /// the general follow camera: dead zone, look ahead and smoothing.
    /// </summary>
    [CreateAssetMenu(menuName = "SoloCam/Behaviours/Follow", fileName = "Follow_Default")]
    public class FollowBehaviour : CamBehaviour
    {
        [SerializeField] Vector2 offset = new Vector2(0f, 1f);
        [SerializeField, Min(0f)] float smoothing = 0.15f;
        [SerializeField] Vector2 deadZoneSize = new Vector2(1.5f, 2f);
        [SerializeField, Min(0f)] float lookAheadDistance = 1.5f;
        [SerializeField, Min(0f)] float lookAheadSmoothing = 0.4f;

        public override Vector2 Evaluate(CamContext context, CamRuntime runtime)
        {
            var deltaTime = context.deltaTime;

            // the dead zone centre only moves when the target pushes past its edges
            runtime.focus = SoloCamMath.DeadZone(runtime.focus, context.targetPosition, deadZoneSize);

            // leans the camera ahead the way the target is moving, and eases back to centre when it stops
            var wantedAhead = Mathf.Abs(context.targetVelocity.x) > 0.1f ? Mathf.Sign(context.targetVelocity.x) * lookAheadDistance : 0f;
            runtime.lookAhead = SoloCamMath.SmoothDamp(runtime.lookAhead, wantedAhead, ref runtime.lookAheadVelocity, lookAheadSmoothing, deltaTime);

            var desired = runtime.focus + offset + new Vector2(runtime.lookAhead, 0f);
            return SoloCamMath.SmoothDamp(runtime.position, desired, ref runtime.smoothVelocity, smoothing, deltaTime);
        }

        public override Vector2 PreviewPosition(Transform stateTransform, Transform target)
        {
            return base.PreviewPosition(stateTransform, target) + offset;
        }

        // green box for the dead zone, orange line for the current look-ahead
        public override void DrawGizmos(Transform stateTransform, CamRuntime runtime)
        {
            Gizmos.color = new Color(0.47f, 0.86f, 0.55f, 1f);
            Gizmos.DrawWireCube(runtime.focus, deadZoneSize);

            Gizmos.color = new Color(1f, 0.63f, 0.38f, 1f);
            Gizmos.DrawLine(runtime.focus, runtime.focus + new Vector2(runtime.lookAhead, 0f));
        }
    }
}
