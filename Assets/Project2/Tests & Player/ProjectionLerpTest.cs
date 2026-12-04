using UnityEngine;

namespace SoloCamera.Explorations
{
    [RequireComponent(typeof(Camera))]
    public class ProjectionLerpTest : MonoBehaviour
    {
        [SerializeField] float duration = 0.6f;
        [SerializeField] float orthoSize = 5f;
        [SerializeField] float fieldOfView = 60f;
        [SerializeField] bool matchFraming = true;

        Camera cam;
        float mix;
        float goal;

        void Awake()
        {
            cam = GetComponent<Camera>();
            mix = cam.orthographic ? 0f : 1f;
            goal = mix;
            Apply();
        }

        void Update()
        {
            if (ExplorationInput.ProjectionPressed())
                goal = goal > 0.5f ? 0f : 1f;

            if (Mathf.Approximately(mix, goal))
                return;

            mix = Mathf.MoveTowards(mix, goal, Time.deltaTime / Mathf.Max(duration, 0.0001f));
            Apply();
        }

        void Apply()
        {
            if (mix <= 0f)
            {
                cam.orthographic = true;
                cam.orthographicSize = orthoSize;
                cam.ResetProjectionMatrix();
                return;
            }

            if (mix >= 1f)
            {
                cam.orthographic = false;
                cam.fieldOfView = CurrentFieldOfView();
                cam.ResetProjectionMatrix();
                return;
            }

            var aspect = cam.aspect;
            var near = cam.nearClipPlane;
            var far = cam.farClipPlane;

            var ortho = Matrix4x4.Ortho(-orthoSize * aspect, orthoSize * aspect, -orthoSize, orthoSize, near, far);
            var perspective = Matrix4x4.Perspective(CurrentFieldOfView(), aspect, near, far);

            cam.projectionMatrix = Lerp(ortho, perspective, Mathf.SmoothStep(0f, 1f, mix));
        }

        float CurrentFieldOfView()
        {
            var distance = Mathf.Abs(transform.position.z);

            if (!matchFraming || distance < 0.01f)
                return fieldOfView;

            return 2f * Mathf.Atan(orthoSize / distance) * Mathf.Rad2Deg;
        }

        static Matrix4x4 Lerp(Matrix4x4 from, Matrix4x4 to, float t)
        {
            var result = new Matrix4x4();

            for (var i = 0; i < 16; i++)
                result[i] = Mathf.Lerp(from[i], to[i], t);

            return result;
        }

        void OnGUI()
        {
            GUI.Label(new Rect(10, 10, 300, 20), $"projection mix {mix:0.00} (Q to switch, E to shake)");
        }
    }
}