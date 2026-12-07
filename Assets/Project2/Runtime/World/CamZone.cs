using UnityEngine;
using UnityEngine.Events;

namespace SoloCamera
{
    /// <summary>
    /// drag-and-drop camera switching: the player walks in and the camera blends to this zone's state, walks out and it goes back.
    /// it only talks to the SoloCam static calls, so it doesn't care where the brain is.
    /// trigger messages need a Rigidbody2D on the player (TopDownPlayerMover already has one) and the player tagged "Player".
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    [AddComponentMenu("SoloCam/Cam Zone")]
    public class CamZone : MonoBehaviour
    {
        public enum ExitMode
        {
            ReturnToPrevious,
            Stay
        }

        [SerializeField] SoloCamState targetState;
        [SerializeField] string playerTag = "Player";
        [SerializeField] bool overrideBlend;
        [SerializeField] CamBlend blend = new CamBlend(0.6f, Ease.EaseInOut);
        [SerializeField] ExitMode exitMode = ExitMode.ReturnToPrevious;
        [SerializeField] UnityEvent onEnter;
        [SerializeField] UnityEvent onExit;

        // a counter instead of a bool, because a player with two colliders would otherwise trigger enter twice and exit early
        int inside;

        public SoloCamState TargetState
        {
            get => targetState;
            set => targetState = value;
        }

        CamBlend? BlendToUse => overrideBlend ? blend : (CamBlend?)null;

        // Reset runs when the component is first added in the editor, here I make the collider a trigger straight away
        void Reset()
        {
            var box = GetComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = new Vector2(4f, 4f);
        }

        void OnTriggerEnter2D(Collider2D other)
        {
            if (!other.CompareTag(playerTag))
                return;

            inside++;

            if (inside != 1)
                return;

            SoloCam.SwitchTo(targetState, BlendToUse);
            onEnter?.Invoke();
        }

        void OnTriggerExit2D(Collider2D other)
        {
            if (!other.CompareTag(playerTag))
                return;

            inside = Mathf.Max(0, inside - 1);

            if (inside != 0)
                return;

            if (exitMode == ExitMode.ReturnToPrevious)
                SoloCam.Release(targetState, BlendToUse);

            onExit?.Invoke();
        }

        // a purple box over the trigger and a line to the state it switches to, so zones are easy to spot in the scene
        void OnDrawGizmos()
        {
            var box = GetComponent<BoxCollider2D>();

            if (box == null)
                return;

            var colour = new Color(0.78f, 0.55f, 1f, 1f);
            Gizmos.color = new Color(colour.r, colour.g, colour.b, 0.12f);
            Gizmos.DrawCube(box.bounds.center, box.bounds.size);
            Gizmos.color = colour;
            Gizmos.DrawWireCube(box.bounds.center, box.bounds.size);

            if (targetState != null)
                Gizmos.DrawLine(box.bounds.center, targetState.transform.position);
        }
    }
}