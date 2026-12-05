using UnityEngine;

namespace SoloCamera
{
    /// <summary>
    /// celeste-style rooms: the camera stays inside whichever room the player is in and slides over when they cross into the next one.
    /// the rooms come from a CamRoomGroup on the state's object or one of its children, because a preset asset can't point at scene objects itself.
    /// </summary>
    [CreateAssetMenu(menuName = "SoloCam/Behaviours/Room Snap", fileName = "RoomSnap_Default")]
    public class RoomSnapBehaviour : CamBehaviour
    {
        [SerializeField, Min(0f)] float slideDuration = 0.45f;
        [SerializeField] Ease slideEase = Ease.EaseInOut;

        [Tooltip("on: follows the player inside rooms bigger than the screen. off: always sits in the middle of the room")]
        [SerializeField] bool followInsideRoom = true;

        [SerializeField, Min(0f)] float smoothing = 0.1f;

        [System.NonSerialized] bool warnedNoRooms;

        public override Vector2 Evaluate(CamContext context, CamRuntime runtime)
        {
            var deltaTime = context.deltaTime;
            var rooms = context.stateTransform != null ? context.stateTransform.GetComponentInChildren<CamRoomGroup>() : null;

            if (rooms == null)
            {
                if (!warnedNoRooms)
                {
                    Debug.LogWarning($"solocam: {name} needs a CamRoomGroup on its state or a child of it, just following for now");
                    warnedNoRooms = true;
                }

                return SoloCamMath.SmoothDamp(runtime.position, context.targetPosition, ref runtime.smoothVelocity, smoothing, deltaTime);
            }

            // between rooms (in a gap) I keep the last room, so the camera doesn't flicker about
            var room = rooms.RoomAt(context.targetPosition);
            if (room == null)
                room = runtime.currentRoom;

            if (room == null)
                return SoloCamMath.SmoothDamp(runtime.position, context.targetPosition, ref runtime.smoothVelocity, smoothing, deltaTime);

            // a new room starts a slide from wherever the camera is, except the very first room, which just eases in
            if (room != runtime.currentRoom)
            {
                if (runtime.currentRoom != null)
                {
                    runtime.roomSliding = true;
                    runtime.roomSlideFrom = runtime.position;
                    runtime.roomSlideTimer = 0f;
                }

                runtime.currentRoom = room;
            }

            var inside = followInsideRoom ? context.targetPosition : room.WorldRect.center;
            inside = room.Clamp(inside, context.viewHalfSize);

            if (runtime.roomSliding)
            {
                runtime.roomSlideTimer += deltaTime;
                var t = slideDuration <= 0f ? 1f : Mathf.Clamp01(runtime.roomSlideTimer / slideDuration);

                if (t >= 1f)
                    runtime.roomSliding = false;

                // zero the smoothing speed so the follow afterwards doesn't kick off with leftover velocity
                runtime.smoothVelocity = Vector2.zero;
                return Vector2.Lerp(runtime.roomSlideFrom, inside, SoloCamMath.Evaluate(slideEase, t));
            }

            return SoloCamMath.SmoothDamp(runtime.position, inside, ref runtime.smoothVelocity, smoothing, deltaTime);
        }

        // highlights the room the camera is in right now
        public override void DrawGizmos(Transform stateTransform, CamRuntime runtime)
        {
            if (runtime.currentRoom == null)
                return;

            var rect = runtime.currentRoom.WorldRect;
            Gizmos.color = new Color(0.36f, 0.85f, 0.75f, 1f);
            Gizmos.DrawWireCube(rect.center, rect.size);
            Gizmos.DrawWireCube(rect.center, rect.size * 0.98f);
        }
    }
}