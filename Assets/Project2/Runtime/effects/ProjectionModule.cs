using UnityEngine;

namespace SoloCamera
{
    /// <summary>
    /// handles orthographic and perspective for the brain, including the smooth switch, which unity can't do on its own.
    /// the trick from the ProjectionLerpTest exploration: blend the two projection matrices, then set the real camera mode once it arrives.
    /// a state's own setting decides which one is wanted, unless SoloCam.SetPerspective has put an override on.
    /// </summary>
    public class ProjectionModule
    {
        float mix;
        float from;
        float to;
        float timer;
        float duration;
        float pendingDuration;
        bool initialised;
        bool? overridePerspective;

        public float CurrentMix => mix;
        public bool TargetPerspective => to > 0.5f;
        public bool HasOverride => overridePerspective.HasValue;

        // the brain calls this whenever a new state goes live, so a state-driven switch takes as long as the blend
        public void NotifyBlend(float blendDuration)
        {
            pendingDuration = blendDuration;
        }

        public void SetOverride(bool perspective, float transitionDuration)
        {
            overridePerspective = perspective;
            pendingDuration = transitionDuration;
        }

        public void ClearOverride(float transitionDuration)
        {
            overridePerspective = null;
            pendingDuration = transitionDuration;
        }

        public void Apply(Camera cam, CamPose pose, float deltaTime)
        {
            var wantedMix = (overridePerspective ?? pose.perspective) ? 1f : 0f;

            // first frame just jumps to whatever's wanted, there's nothing to transition from yet
            if (!initialised)
            {
                mix = from = to = wantedMix;
                initialised = true;
            }

            if (!Mathf.Approximately(wantedMix, to))
            {
                from = mix;
                to = wantedMix;
                timer = 0f;
                duration = pendingDuration;
            }

            if (mix != to)
            {
                if (duration <= 0f)
                {
                    mix = to;
                }
                else
                {
                    timer += deltaTime;
                    mix = Mathf.Lerp(from, to, Mathf.Clamp01(timer / duration));
                }
            }

            Write(cam, pose);
        }

        // once the switch arrives at either end, the camera goes back to unity's own projection,
        // otherwise it would keep the last blended matrix and ignore any later fov or size changes
        void Write(Camera cam, CamPose pose)
        {
            if (mix <= 0f)
            {
                cam.orthographic = true;
                cam.ResetProjectionMatrix();
                return;
            }

            if (mix >= 1f)
            {
                cam.orthographic = false;
                cam.fieldOfView = pose.fov;
                cam.ResetProjectionMatrix();
                return;
            }

            var aspect = cam.aspect;
            var near = cam.nearClipPlane;
            var far = cam.farClipPlane;
            var size = pose.orthoSize;

            // aspect goes on the width (left/right), size is the half height (bottom/top)
            var ortho = Matrix4x4.Ortho(-size * aspect, size * aspect, -size, size, near, far);
            var perspective = Matrix4x4.Perspective(pose.fov, aspect, near, far);

            cam.projectionMatrix = Lerp(ortho, perspective, SoloCamMath.Evaluate(Ease.EaseInOut, mix));
        }

        static Matrix4x4 Lerp(Matrix4x4 a, Matrix4x4 b, float t)
        {
            var result = new Matrix4x4();

            for (var i = 0; i < 16; i++)
                result[i] = Mathf.Lerp(a[i], b[i], t);

            return result;
        }
    }
}