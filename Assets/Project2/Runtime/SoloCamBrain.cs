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

        // - 1 when not blending, otherwise blendTimer / blendDuration clamped 0..1
        public float BlendProgress => 1f;

        // - read from the zoom module
        public float ZoomMultiplier => 1f;
        public float ZoomTarget => 1f;

        // - read from the shake module
        public int ShakeCount => 0;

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

            // - clear destroyed states out of the stack first (RemoveDestroyedStates)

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

            // - tick the shake module, get offset + roll
            // - add the offset to the position, put roll on transform.rotation z
            // - only set orthographicSize when zoom isn't blocked

            transform.position = pose.position;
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
            // - do nothing if only one state is left
            // - remove the top of the stack
            // - store the blend as pendingBlend if one was given
        }

        public void Shake(ShakePreset preset)
        {
            // - hand the preset to the shake module
        }

        public void Shake(float strength, float duration)
        {
            // - add a quick shake: strength, frequency 20, duration, both axes, no roll, no curve
        }

        public void StopShakes()
        {
            // - clear every running shake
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
            // - if the blend is finished, return the live pose
            // - move the blend timer on
            // - ease the progress with SoloCamMath.Evaluate
            // - lerp from blendFrom to the live pose
            return livePose;
        }

        void RemoveDestroyedStates()
        {
            // - loop backwards through the stack
            // - remove any entry that's null (its object got deleted)
        }
    }
}