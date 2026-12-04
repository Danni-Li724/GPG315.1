using System.Collections.Generic;
using UnityEngine;

namespace SoloCamera
{
    /// <summary>
    /// goes on the Main Camera and is the only script that ever moves it.
    /// it keeps a stack of states (top one is live), blends whenever the top changes, layers zoom and shake on top, and writes it all to the camera every LateUpdate.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    [DisallowMultipleComponent]
    public class SoloCamBrain : MonoBehaviour
    {
        [SerializeField] SoloCamState startState;
        [SerializeField] CamBlend defaultBlend = new CamBlend(0.8f, Ease.EaseInOut);
        [SerializeField] bool ignoreTimeScale;

        readonly List<SoloCamState> stack = new List<SoloCamState>();
        readonly ShakeModule shake = new ShakeModule();
        readonly ZoomModule zoom = new ZoomModule();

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

        public SoloCamState Live => live;
        public IReadOnlyList<SoloCamState> Stack => stack;

        public float BlendProgress => blendDuration <= 0f ? 1f : Mathf.Clamp01(blendTimer / blendDuration);

        // - read from the zoom module
        public float ZoomMultiplier => 1f;
        public float ZoomTarget => 1f;

        public int ShakeCount => shake.Count;

        // - true if pixelPerfect is a Behaviour and it's enabled
        public bool ZoomBlocked => false;

        void Awake()
        {
            cam = GetComponent<Camera>();
            cam.orthographic = true;

            // - grab the PixelPerfectCamera by name with GetComponent("PixelPerfectCamera")

            cameraZ = transform.position.z > -0.5f ? -10f : transform.position.z;
            lastPose = new CamPose(new Vector3(transform.position.x, transform.position.y, cameraZ), cam.orthographicSize);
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

            // - tick the zoom module for this frame's multiplier (use 1 if ZoomBlocked)
            // - pass the multiplier into live.Evaluate as the last argument

            var pose = live.Evaluate(deltaTime, cam.aspect, cameraZ);
            pose = UpdateBlend(pose, deltaTime);

            var shakeOffset = shake.Tick(deltaTime, out var roll);

            transform.position = pose.position + new Vector3(shakeOffset.x, shakeOffset.y, 0f);
            transform.rotation = Quaternion.Euler(0f, 0f, roll);

            // - only set orthographicSize when zoom isn't blocked
            cam.orthographicSize = pose.orthoSize;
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
            // - bail out if WarnIfZoomBlocked says so
            // - set the zoom module's target
        }

        public void ResetZoom(float duration)
        {
            // - bail out if blocked
            // - reset the zoom module back to 1
        }

        bool WarnIfZoomBlocked()
        {
            // - return false if zoom isn't blocked
            // - warn once that the pixel perfect camera controls the size
            // - return true
            return false;
        }

        void MakeLive(SoloCamState state, CamBlend blend)
        {
            live = state;
            blendFrom = lastPose;
            blendTimer = 0f;
            blendDuration = blend.duration;
            blendEase = blend.ease;

            state.OnBecameLive(lastPose);
            SoloCam.RaiseLiveStateChanged(state);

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