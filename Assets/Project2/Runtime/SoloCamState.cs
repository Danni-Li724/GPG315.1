using UnityEngine;

namespace SoloCamera
{
    /// <summary>
    /// one camera setup: who to follow, which behaviour preset, how zoomed in, which bounds, and how to blend in.
    /// it sits on an empty object, and while it's on top of the brain's stack the brain asks it for a pose every frame.
    /// the preset does the maths, CamBounds keeps it inside the level, and CamRuntime remembers its state between frames.
    /// </summary>
    [AddComponentMenu("SoloCam/SoloCam State")]
    public class SoloCamState : MonoBehaviour
    {
        [SerializeField] Transform target;
        [SerializeField] CamBehaviour behaviour;
        [SerializeField, Min(0.1f)] float orthoSize = 5f;
        [SerializeField] CamBounds bounds;
        [SerializeField] bool overrideBlend;
        [SerializeField] CamBlend blend = new CamBlend(0.6f, Ease.EaseInOut);

        readonly CamRuntime runtime = new CamRuntime();
        bool hasBeenLive;
        bool warnedMissing;
        float lastSize;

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

        // the brain passes the zoom in, so the size and the bounds clamp both use the zoomed view.
        // without that, zooming out near a level edge would show past the bounds
        public CamPose Evaluate(float deltaTime, float aspect, float cameraZ, float zoomMultiplier = 1f)
        {
            var size = orthoSize * zoomMultiplier;
            var halfSize = new Vector2(size * aspect, size);
            lastSize = size;

            if (behaviour == null || (behaviour.NeedsTarget && target == null))
            {
                if (!warnedMissing)
                {
                    Debug.LogWarning($"solocam state {name}: {(behaviour == null ? "no behaviour preset" : "no target")}, holding still");
                    warnedMissing = true;
                }

                return MakePose(runtime.position, cameraZ, size);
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

            return MakePose(desired, cameraZ, size);
        }

        public CamPose PreviewPose(float aspect, float cameraZ)
        {
            Vector2 position;

            if (behaviour != null)
                position = behaviour.PreviewPosition(transform, target);
            else
                position = target != null ? (Vector2)target.position : (Vector2)transform.position;

            if (bounds != null)
                position = bounds.Clamp(position, new Vector2(orthoSize * aspect, orthoSize));

            return MakePose(position, cameraZ, orthoSize);
        }

        static CamPose MakePose(Vector2 position, float cameraZ, float size)
        {
            return new CamPose(new Vector3(position.x, position.y, cameraZ), size);
        }

        // the box uses the zoomed size while playing, so it matches what's actually on screen
        void OnDrawGizmosSelected()
        {
            var cam = Camera.main;
            var aspect = cam != null ? cam.aspect : 16f / 9f;
            var playing = Application.isPlaying && hasBeenLive;
            var size = playing ? lastSize : orthoSize;
            var centre = playing ? runtime.position : (Vector2)PreviewPose(aspect, 0f).position;

            Gizmos.color = new Color(0.62f, 0.83f, 1f, 0.9f);
            Gizmos.DrawWireCube(centre, new Vector2(size * aspect, size) * 2f);

            if (playing && behaviour != null)
                behaviour.DrawGizmos(transform, runtime);
        }
    }
}