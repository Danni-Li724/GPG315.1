using UnityEngine;

namespace SoloCamera
{
    /// <summary>
    /// one camera setup: who to follow, which behaviour preset, size, projection, bounds and how to blend in.
    /// while it's on top of the brain's stack the brain asks it for a pose every frame.
    /// in perspective it backs the camera off so the gameplay plane (z 0) shows the same area it would in orthographic.
    /// </summary>
    [AddComponentMenu("SoloCam/SoloCam State")]
    public class SoloCamState : MonoBehaviour
    {
        [SerializeField] Transform target;
        [SerializeField] CamBehaviour behaviour;
        [SerializeField, Min(0.1f)] float orthoSize = 5f;
        [SerializeField] bool perspective;
        [SerializeField, Range(10f, 120f)] float fieldOfView = 60f;
        [SerializeField] bool matchFraming = true;
        [SerializeField, Min(0.5f)] float perspectiveDistance = 10f;
        [SerializeField] CamBounds bounds;
        [SerializeField] bool overrideBlend;
        [SerializeField] CamBlend blend = new CamBlend(0.6f, Ease.EaseInOut);

        readonly CamRuntime runtime = new CamRuntime();
        bool hasBeenLive;
        bool warnedMissing;
        Vector2 lastHalfSize;

        public Transform Target
        {
            get => target;
            set => target = value;
        }

        public CamBehaviour Behaviour
        {
            get => behaviour;
            set => behaviour = value;
        }

        public CamBounds Bounds
        {
            get => bounds;
            set => bounds = value;
        }

        public float OrthoSize => orthoSize;
        public bool Perspective => perspective;

        public CamBlend GetBlend(CamBlend fallback)
        {
            return overrideBlend ? blend : fallback;
        }

        public void OnBecameLive(CamPose currentPose)
        {
            var targetPosition = target != null ? (Vector2)target.position : (Vector2)currentPose.position;
            runtime.Reset(currentPose.position, targetPosition);
            hasBeenLive = true;
        }

        public CamPose Evaluate(float deltaTime, float aspect, float cameraZ, float zoomMultiplier = 1f)
        {
            var size = orthoSize * zoomMultiplier;
            var halfSize = ViewHalfSize(size, aspect, zoomMultiplier);
            var z = perspective ? -PerspectiveDistance(size, zoomMultiplier) : cameraZ;
            lastHalfSize = halfSize;

            if (behaviour == null || (behaviour.NeedsTarget && target == null))
            {
                if (!warnedMissing)
                {
                    Debug.LogWarning($"solocam state {name}: {(behaviour == null ? "no behaviour preset" : "no target")}, holding still");
                    warnedMissing = true;
                }

                return MakePose(runtime.position, z, size);
            }

            warnedMissing = false;

            var targetPosition = target != null ? (Vector2)target.position : runtime.position;

            var targetVelocity = runtime.hasLastTarget && deltaTime > 0f
                ? (targetPosition - runtime.lastTargetPosition) / deltaTime
                : Vector2.zero;

            var context = new CamContext
            {
                stateTransform = transform,
                targetPosition = targetPosition,
                targetVelocity = targetVelocity,
                viewHalfSize = halfSize,
                deltaTime = deltaTime
            };

            var desired = behaviour.Evaluate(context, runtime);

            if (bounds != null)
                desired = bounds.Clamp(desired, halfSize);

            runtime.position = desired;
            runtime.lastTargetPosition = targetPosition;
            runtime.hasLastTarget = true;

            return MakePose(desired, z, size);
        }

        public CamPose PreviewPose(float aspect, float cameraZ)
        {
            Vector2 position;

            if (behaviour != null)
                position = behaviour.PreviewPosition(transform, target);
            else
                position = target != null ? (Vector2)target.position : (Vector2)transform.position;

            if (bounds != null)
                position = bounds.Clamp(position, ViewHalfSize(orthoSize, aspect, 1f));

            var z = perspective ? -PerspectiveDistance(orthoSize, 1f) : cameraZ;
            return MakePose(position, z, orthoSize);
        }

        // how much of the gameplay plane is visible. with match framing on that's just the size,
        // with it off it depends on how far back the camera is and how wide the field of view is
        Vector2 ViewHalfSize(float size, float aspect, float zoomMultiplier)
        {
            var halfHeight = perspective && !matchFraming
                ? perspectiveDistance * zoomMultiplier * Mathf.Tan(fieldOfView * 0.5f * Mathf.Deg2Rad)
                : size;

            return new Vector2(halfHeight * aspect, halfHeight);
        }

        // match framing works out the distance where the fov shows exactly the same height as the ortho size.
        // Mathf.Tan works in radians, so the field of view (in degrees) has to be converted first.
        // zooming in perspective moves the camera closer (a dolly) instead of changing the fov
        float PerspectiveDistance(float size, float zoomMultiplier)
        {
            if (!matchFraming)
                return perspectiveDistance * zoomMultiplier;

            return size / Mathf.Tan(fieldOfView * 0.5f * Mathf.Deg2Rad);
        }

        CamPose MakePose(Vector2 position, float z, float size)
        {
            return new CamPose(new Vector3(position.x, position.y, z), size, fieldOfView, perspective);
        }

        void OnDrawGizmosSelected()
        {
            var cam = Camera.main;
            var aspect = cam != null ? cam.aspect : 16f / 9f;
            var playing = Application.isPlaying && hasBeenLive;
            var halfSize = playing ? lastHalfSize : ViewHalfSize(orthoSize, aspect, 1f);
            var centre = playing ? runtime.position : (Vector2)PreviewPose(aspect, 0f).position;

            Gizmos.color = new Color(0.62f, 0.83f, 1f, 0.9f);
            Gizmos.DrawWireCube(centre, halfSize * 2f);

            if (playing && behaviour != null)
                behaviour.DrawGizmos(transform, runtime);
        }
    }
}