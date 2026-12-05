using System.Collections.Generic;
using UnityEngine;

namespace SoloCamera
{
    /// <summary>
    /// goes on the Main Camera and is the only script that ever moves it.
    /// it keeps a stack of states (top one is live), blends whenever the top changes, layers zoom, shake, pixel snap and the projection switch on top,
    /// and writes it all to the camera every LateUpdate.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    [DisallowMultipleComponent]
    public class SoloCamBrain : MonoBehaviour
    {
        [SerializeField] SoloCamState startState;
        [SerializeField] CamBlend defaultBlend = new CamBlend(0.8f, Ease.EaseInOut);
        [SerializeField] bool ignoreTimeScale;
        [SerializeField] bool pixelSnap;
        [SerializeField, Min(1f)] float pixelsPerUnit = 16f;
        [SerializeField] bool logStateChanges;

        readonly List<SoloCamState> stack = new List<SoloCamState>();
        readonly ShakeModule shake = new ShakeModule();
        readonly ZoomModule zoom = new ZoomModule();
        readonly ProjectionModule projection = new ProjectionModule();

        Camera cam;
        Component pixelPerfect;
        bool warnedZoomBlocked;
        float cameraZ;
        SoloCamState live;
        CamPose lastPose;
        CamPose blendFrom;
        float blendTimer;
        float blendDuration;
        Ease blendEase;
        CamBlend? pendingBlend;

        public SoloCamState StartState
        {
            get => startState;
            set => startState = value;
        }

        public bool PixelSnapEnabled
        {
            get => pixelSnap;
            set => pixelSnap = value;
        }

        public SoloCamState Live => live;
        public IReadOnlyList<SoloCamState> Stack => stack;
        public float BlendProgress => blendDuration <= 0f ? 1f : Mathf.Clamp01(blendTimer / blendDuration);
        public float ZoomMultiplier => zoom.Current;
        public float ZoomTarget => zoom.Target;
        public int ShakeCount => shake.Count;
        public float ProjectionMix => projection.CurrentMix;
        public bool IsPerspective => projection.TargetPerspective;
        public bool HasPerspectiveOverride => projection.HasOverride;

        // a pixel perfect camera sets the size itself every frame, so zoom would just fight it
        public bool ZoomBlocked => pixelPerfect is Behaviour behaviour && behaviour.enabled;

        void Awake()
        {
            cam = GetComponent<Camera>();

            // looked up by name so it works with either unity package that has a PixelPerfectCamera, without depending on one
            pixelPerfect = GetComponent("PixelPerfectCamera");

            cameraZ = transform.position.z > -0.5f ? -10f : transform.position.z;
            lastPose = new CamPose(new Vector3(transform.position.x, transform.position.y, cameraZ), cam.orthographicSize, cam.fieldOfView, !cam.orthographic);
        }

        void OnEnable()
        {
            SoloCam.SetBrain(this);
        }

        void OnDisable()
        {
            SoloCam.ClearBrain(this);
        }

        void Start()
        {
            if (startState == null)
            {
                startState = FindAnyObjectByType<SoloCamState>();

                if (startState == null)
                {
                    Debug.LogWarning("solocam brain: no start state and no SoloCamState in the scene, the camera won't move");
                    return;
                }

                Debug.LogWarning($"solocam brain: no start state set, using {startState.name}");
            }

            stack.Add(startState);
            MakeLive(startState, CamBlend.Cut);
        }

        void LateUpdate()
        {
            var deltaTime = ignoreTimeScale ? Time.unscaledDeltaTime : Time.deltaTime;

            RemoveDestroyedStates();

            var wanted = stack.Count > 0 ? stack[stack.Count - 1] : null;

            if (wanted != null && wanted != live)
                MakeLive(wanted, pendingBlend ?? wanted.GetBlend(defaultBlend));

            pendingBlend = null;

            if (live == null)
                return;

            var zoomMultiplier = ZoomBlocked ? 1f : zoom.Tick(deltaTime);

            var pose = live.Evaluate(deltaTime, cam.aspect, cameraZ, zoomMultiplier);
            pose = UpdateBlend(pose, deltaTime);

            var shakeOffset = shake.Tick(deltaTime, out var roll);
            var position = pose.position + new Vector3(shakeOffset.x, shakeOffset.y, 0f);

            // snapping only means anything in orthographic, in perspective pixels don't line up with world units anyway
            if (pixelSnap && projection.CurrentMix <= 0f)
                position = PixelSnap.Snap(position, pixelsPerUnit);

            transform.position = position;
            transform.rotation = Quaternion.Euler(0f, 0f, roll);

            if (!ZoomBlocked)
                cam.orthographicSize = pose.orthoSize;

            projection.Apply(cam, pose, deltaTime);
            lastPose = pose;
        }

        public void SwitchTo(SoloCamState state, CamBlend? blend = null)
        {
            if (state == null)
                return;

            stack.Remove(state);
            stack.Add(state);

            if (blend.HasValue)
                pendingBlend = blend;
        }

        public void Release(SoloCamState state, CamBlend? blend = null)
        {
            if (state == null)
                return;

            var wasTop = stack.Count > 0 && stack[stack.Count - 1] == state;
            stack.Remove(state);

            if (stack.Count == 0 && startState != null)
                stack.Add(startState);

            if (wasTop && blend.HasValue)
                pendingBlend = blend;
        }

        public void ReturnToPrevious(CamBlend? blend = null)
        {
            if (stack.Count <= 1)
                return;

            stack.RemoveAt(stack.Count - 1);

            if (blend.HasValue)
                pendingBlend = blend;
        }

        public void Shake(ShakePreset preset)
        {
            shake.Add(preset);
        }

        public void Shake(float strength, float duration)
        {
            shake.Add(strength, 20f, duration, Vector2.one, 0f, null);
        }

        public void StopShakes()
        {
            shake.StopAll();
        }

        public void ZoomTo(float multiplier, float duration, Ease ease)
        {
            if (WarnIfZoomBlocked())
                return;

            zoom.SetTarget(multiplier, duration, ease);
        }

        public void ResetZoom(float duration)
        {
            if (WarnIfZoomBlocked())
                return;

            zoom.Reset(duration);
        }

        public void SetPerspective(bool perspective, float duration)
        {
            projection.SetOverride(perspective, duration);
        }

        public void ToggleProjection(float duration)
        {
            projection.SetOverride(!projection.TargetPerspective, duration);
        }

        public void ClearPerspectiveOverride(float duration)
        {
            projection.ClearOverride(duration);
        }

        bool WarnIfZoomBlocked()
        {
            if (!ZoomBlocked)
                return false;

            if (!warnedZoomBlocked)
            {
                Debug.LogWarning("solocam brain: a Pixel Perfect Camera controls the size on this camera, so zoom is turned off");
                warnedZoomBlocked = true;
            }

            return true;
        }

        void MakeLive(SoloCamState state, CamBlend blend)
        {
            live = state;
            blendFrom = lastPose;
            blendTimer = 0f;
            blendDuration = blend.duration;
            blendEase = blend.ease;

            projection.NotifyBlend(blend.duration);
            state.OnBecameLive(lastPose);
            SoloCam.RaiseLiveStateChanged(state);

            if (logStateChanges)
                Debug.Log($"solocam brain: {state.name} is live (blend {blend.duration}s)");
        }

        CamPose UpdateBlend(CamPose livePose, float deltaTime)
        {
            if (blendTimer >= blendDuration)
                return livePose;

            blendTimer += deltaTime;
            var t = SoloCamMath.Evaluate(blendEase, blendTimer / blendDuration);
            return CamPose.Lerp(blendFrom, livePose, t);
        }

        void RemoveDestroyedStates()
        {
            for (var i = stack.Count - 1; i >= 0; i--)
            {
                if (stack[i] == null)
                    stack.RemoveAt(i);
            }
        }
    }
}