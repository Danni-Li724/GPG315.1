using UnityEngine;

namespace SoloCamera
{
    /// <summary>
    /// follows X closely with a dead zone and look-ahead, but ignores small hops on Y so the screen doesn't bob every jump.
    /// once the player stops moving vertically (landed on a new platform), the camera eases up or down to them.
    /// </summary>
    [CreateAssetMenu(menuName = "SoloCam/Behaviours/Side Scroll", fileName = "SideScroll_Platformer")]
    public class SideScrollBehaviour : CamBehaviour
    {
        [SerializeField] Vector2 offset = new Vector2(0f, 1f);
        [SerializeField, Min(0f)] float horizontalSmoothing = 0.12f;
        [SerializeField, Min(0f)] float verticalSmoothing = 0.35f;
        [SerializeField, Min(0f)] float deadZoneWidth = 1.5f;

        [Tooltip("how far the player can jump or fall before the camera follows on Y straight away")]
        [SerializeField, Min(0f)] float verticalBand = 2f;

        [Tooltip("how fast the camera catches up on Y once the player is standing still vertically")]
        [SerializeField, Min(0f)] float recentreSpeed = 4f;

        [SerializeField, Min(0f)] float lookAheadDistance = 2f;
        [SerializeField, Min(0f)] float lookAheadSmoothing = 0.5f;

        public override Vector2 Evaluate(CamContext context, CamRuntime runtime)
        {
            var deltaTime = context.deltaTime;
            var target = context.targetPosition;
            var focus = runtime.focus;

            // x: plain dead zone, the camera only moves once the player pushes past the edge
            var halfWidth = deadZoneWidth * 0.5f;
            var dx = target.x - focus.x;

            if (dx > halfWidth)
                focus.x += dx - halfWidth;
            else if (dx < -halfWidth)
                focus.x += dx + halfWidth;

            // y: big jumps and falls past the band get followed straight away
            var dy = target.y - focus.y;

            if (Mathf.Abs(dy) > verticalBand)
                focus.y += dy - Mathf.Sign(dy) * verticalBand;

            // once vertical movement stops (standing on something), here I ease the focus onto the player so a higher platform ends up centred
            if (Mathf.Abs(context.targetVelocity.y) < 0.05f)
                focus.y = Mathf.MoveTowards(focus.y, target.y, recentreSpeed * deltaTime);

            runtime.focus = focus;

            var wantedAhead = Mathf.Abs(context.targetVelocity.x) > 0.1f ? Mathf.Sign(context.targetVelocity.x) * lookAheadDistance : 0f;
            runtime.lookAhead = SoloCamMath.SmoothDamp(runtime.lookAhead, wantedAhead, ref runtime.lookAheadVelocity, lookAheadSmoothing, deltaTime);

            // separate smoothing per axis, so Y can lag more than X and landings feel calm
            var x = SoloCamMath.SmoothDamp(runtime.position.x, focus.x + offset.x + runtime.lookAhead, ref runtime.smoothVelocity.x, horizontalSmoothing, deltaTime);
            var y = SoloCamMath.SmoothDamp(runtime.position.y, focus.y + offset.y, ref runtime.smoothVelocity.y, verticalSmoothing, deltaTime);

            return new Vector2(x, y);
        }

        public override Vector2 PreviewPosition(Transform stateTransform, Transform target)
        {
            return base.PreviewPosition(stateTransform, target) + offset;
        }

        // green lines for the dead zone width, blue lines for the vertical band
        public override void DrawGizmos(Transform stateTransform, CamRuntime runtime)
        {
            var focus = runtime.focus;
            var halfWidth = deadZoneWidth * 0.5f;

            Gizmos.color = new Color(0.47f, 0.86f, 0.55f, 1f);
            Gizmos.DrawLine(new Vector2(focus.x - halfWidth, focus.y - verticalBand), new Vector2(focus.x - halfWidth, focus.y + verticalBand));
            Gizmos.DrawLine(new Vector2(focus.x + halfWidth, focus.y - verticalBand), new Vector2(focus.x + halfWidth, focus.y + verticalBand));

            Gizmos.color = new Color(0.55f, 0.75f, 1f, 1f);
            Gizmos.DrawLine(new Vector2(focus.x - 2f, focus.y + verticalBand), new Vector2(focus.x + 2f, focus.y + verticalBand));
            Gizmos.DrawLine(new Vector2(focus.x - 2f, focus.y - verticalBand), new Vector2(focus.x + 2f, focus.y - verticalBand));
        }
    }
}