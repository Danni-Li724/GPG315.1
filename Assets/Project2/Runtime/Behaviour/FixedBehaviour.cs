using UnityEngine;

namespace SoloCamera
{
    /// <summary>
    /// a camera that stays put, for boss rooms, shops or "look over there" moments, usually switched to by a CamZone.
    /// by default it sits on its state's own object, so moving that object in the scene is all the setup it needs.
    /// </summary>
    [CreateAssetMenu(menuName = "SoloCam/Behaviours/Fixed", fileName = "Fixed_Point")]
    public class FixedBehaviour : CamBehaviour
    {
        [SerializeField] bool useStatePosition = true;
        [SerializeField] Vector2 worldPoint;
        [SerializeField, Min(0f)] float smoothing = 0.3f;

        public override bool NeedsTarget => false;

        public override Vector2 Evaluate(CamContext context, CamRuntime runtime)
        {
            var point = Point(context.stateTransform);

            // still smoothed, so even a cut to this state slides in instead of popping
            return SoloCamMath.SmoothDamp(runtime.position, point, ref runtime.smoothVelocity, smoothing, context.deltaTime);
        }

        public override Vector2 PreviewPosition(Transform stateTransform, Transform target)
        {
            return Point(stateTransform);
        }

        public override void DrawGizmos(Transform stateTransform, CamRuntime runtime)
        {
            var point = Point(stateTransform);
            Gizmos.color = new Color(1f, 0.63f, 0.38f, 1f);
            Gizmos.DrawLine(point + new Vector2(-0.4f, 0f), point + new Vector2(0.4f, 0f));
            Gizmos.DrawLine(point + new Vector2(0f, -0.4f), point + new Vector2(0f, 0.4f));
        }

        Vector2 Point(Transform stateTransform)
        {
            return useStatePosition && stateTransform != null ? (Vector2)stateTransform.position : worldPoint;
        }
    }
}