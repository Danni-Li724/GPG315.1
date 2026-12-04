using System.Collections;
using UnityEngine;

namespace SoloCamera.Explorations
{
    /// <summary>
    /// a rough first go at rpg maker style camera moves: glide through a few points, pause at each one, then hand control back.
    /// it switches off the follow script while it plays and turns it back on after, which is the same idea CamCutscene will use with the brain later.
    /// nothing else depends on this, it's just here to try out coroutine timing and easing before writing the real thing.
    /// </summary>
    public class PathMoveTest : MonoBehaviour
    {
        // the stops in order, empty child objects work best so they can be dragged around in the scene
        [SerializeField] Transform[] points;

        // how long each glide takes and how long to sit at each stop
        [SerializeField] float moveTime = 1.5f;
        [SerializeField] float pauseTime = 0.75f;

        // when this is on it stops at every point until Continue() is called, like waiting for a dialogue line to finish
        [SerializeField] bool waitAtEachPoint;

        // the follow script on the same rig, it gets turned off while the path plays so the two don't fight over the camera
        [SerializeField] Behaviour followToPause;

        [SerializeField] bool playOnStart;

        Coroutine running;
        bool continueRequested;

        public bool IsPlaying => running != null;

        void Start()
        {
            if (playOnStart)
                Play();
        }

        // ContextMenu means this shows up in the component's three-dot menu, so it can be tested in play mode without any input code
        [ContextMenu("Play")]
        public void Play()
        {
            if (points == null || points.Length == 0)
            {
                Debug.LogWarning("path move test: no points set");
                return;
            }

            // here I stop any run that's already going so pressing play twice restarts instead of stacking two coroutines
            if (running != null)
                StopCoroutine(running);

            running = StartCoroutine(Run());
        }

        [ContextMenu("Continue")]
        public void Continue()
        {
            continueRequested = true;
        }

        [ContextMenu("Stop")]
        public void Stop()
        {
            if (running == null)
                return;

            StopCoroutine(running);
            Finish();
        }

        IEnumerator Run()
        {
            if (followToPause != null)
                followToPause.enabled = false;

            Debug.Log("path move test: started");

            for (var i = 0; i < points.Length; i++)
            {
                if (points[i] == null)
                    continue;

                yield return MoveTo(points[i].position);

                Debug.Log($"path move test: arrived at {points[i].name}");

                if (waitAtEachPoint)
                {
                    // the camera just holds still here until something calls Continue(), the same flow as a "wait for continue" waypoint
                    continueRequested = false;
                    Debug.Log("path move test: waiting, use Continue from the component menu");
                    yield return new WaitUntil(() => continueRequested);
                }
                else if (pauseTime > 0f)
                {
                    yield return new WaitForSeconds(pauseTime);
                }
            }

            Finish();
        }

        // here I glide from wherever the camera is to the next point, keeping the camera's own z so the 2D framing doesn't change
        IEnumerator MoveTo(Vector3 destination)
        {
            var from = transform.position;
            var to = new Vector3(destination.x, destination.y, from.z);

            if (moveTime <= 0f)
            {
                transform.position = to;
                yield break;
            }

            var elapsed = 0f;

            while (elapsed < moveTime)
            {
                elapsed += Time.deltaTime;

                // SmoothStep eases in and out, so it starts and stops gently instead of snapping into constant speed
                var t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / moveTime));
                transform.position = Vector3.Lerp(from, to, t);

                yield return null;
            }

            transform.position = to;
        }

        // giving control back to gameplay, this is what CamCutscene's return-to-gameplay blend will replace later
        void Finish()
        {
            running = null;

            if (followToPause != null)
                followToPause.enabled = true;

            Debug.Log("path move test: finished");
        }

        // draws the route in the scene view so the stops are easy to place, even when nothing is selected
        void OnDrawGizmos()
        {
            if (points == null)
                return;

            Gizmos.color = new Color(1f, 0.42f, 0.54f);

            for (var i = 0; i < points.Length; i++)
            {
                if (points[i] == null)
                    continue;

                Gizmos.DrawWireSphere(points[i].position, 0.25f);

                if (i + 1 < points.Length && points[i + 1] != null)
                    Gizmos.DrawLine(points[i].position, points[i + 1].position);
            }
        }
    }
}