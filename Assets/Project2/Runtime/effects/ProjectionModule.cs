using UnityEngine;

namespace SoloCamera
{
    /// <summary>
    /// handles orthographic and perspective for the brain, including the smooth switch between them, which unity can't do on its own.
    /// </summary>
    public class ProjectionModule
    {
        float mix;   // how far through the switch the camera is: 0 = fully orthographic, 1 = fully perspective.
        float from;  // from and to are where the current switch started and where it's heading, so a switch can turn around halfway without jumping
        float to;
        
        float timer;
        float duration;
        float pendingDuration;

        bool initialised;
        
        bool? overridePerspective;

        // read-only bits for the brain, the inspector and the debug HUD
        public float CurrentMix => mix;
        public bool TargetPerspective => to > 0.5f;
        public bool HasOverride => overridePerspective.HasValue;

        // the brain calls this whenever a new state goes live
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

        // the brain calls this at the very end of LateUpdate, after the pose (position, size, fov) has been worked out
        public void Apply(Camera cam, CamPose pose, float deltaTime)
        {
            // here I work out where mix should end up: the override wins if there is one, otherwise the state's own setting.
            // the ?? means "use the override, and if it's null use pose.perspective instead"
            var wantedMix = (overridePerspective ?? pose.perspective) ? 1f : 0f;
            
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

            // move mix towards the target over the switch's duration.
            // a duration of 0 is a hard cut, which also avoids dividing by zero below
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

        // here I actually change the camera, either using unity's own modes at the ends or a blended matrix in the middle
        void Write(Camera cam, CamPose pose)
        {
            // at either end of the switch the camera goes back to unity's own projection.
            // once camera.projectionMatrix has been set by hand, unity ignores orthographic, orthographicSize and fieldOfView
            // until ResetProjectionMatrix is called, so without these resets the camera would keep the last blended matrix
            // forever and stop reacting to zoom or fov changes. that was one of my bugs:
            // the camera got stuck in perspective because I forgot the reset at the perspective end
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

            // from here on the camera is somewhere in the middle of a switch, so I build both matrices
            // with the same settings and blend between them
            var aspect = cam.aspect;
            var near = cam.nearClipPlane;
            var far = cam.farClipPlane;
            var size = pose.orthoSize;

            // the orthographic matrix. orthographic size is the HALF HEIGHT of the view, so bottom and top are -size and size.
            // the width is the height times the aspect ratio, so aspect goes on left and right.
            // I originally had aspect on bottom/top instead, and the picture squashed the moment a switch started
            var ortho = Matrix4x4.Ortho(-size * aspect, size * aspect, -size, size, near, far);

            // the perspective matrix, using the same fov unity would use at the perspective end
            // its bottom row is what makes w equal to the distance, which is how it differs from orthographic
            var perspective = Matrix4x4.Perspective(pose.fov, aspect, near, far);

            // the raw mix goes through an ease first, so the depth eases in and out like the rest of SoloCam's blends.
            // with match framing on, SoloCamState puts the camera at the distance where perspective shows the same height
            // as orthographic. 
            cam.projectionMatrix = Lerp(ortho, perspective, SoloCamMath.Evaluate(Ease.EaseInOut, mix));
        }

        // unity doesn't have a lerp for matrices, so I blended each of the 16 number in the 4x4 matrix between its perspective and orthographic value,
        // at t = 0 this gives back the orthographic matrix exactly, at t = 1 the perspective one,
        // and in between a camera that's part of each, which no real lens could do but looks great for a transition
        // there's one problem tho: the depth numbers get blended too, so depth isn't exact mid-switch...draw order still comes out right though, which is all a 2D game needs
        static Matrix4x4 Lerp(Matrix4x4 a, Matrix4x4 b, float t)
        {
            var result = new Matrix4x4();

            for (var i = 0; i < 16; i++)
                result[i] = Mathf.Lerp(a[i], b[i], t);

            return result;
        }
    }
}