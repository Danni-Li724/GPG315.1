using System;
using UnityEngine;

namespace SoloCamera
{
    /// <summary>
    /// a snapshot of where the camera should be this frame: position, size, field of view and whether it wants perspective.
    /// states hand one of these to the brain, blending is lerping between two, and ProjectionModule reads the perspective flag.
    /// </summary>
    public struct CamPose
    {
        public Vector3 position;
        public float orthoSize;
        public float fov;
        public bool perspective;

        public CamPose(Vector3 position, float orthoSize) : this(position, orthoSize, 60f, false)
        {
        }

        public CamPose(Vector3 position, float orthoSize, float fov, bool perspective)
        {
            this.position = position;
            this.orthoSize = orthoSize;
            this.fov = fov;
            this.perspective = perspective;
        }

        public static CamPose Lerp(CamPose from, CamPose to, float t)
        {
            return new CamPose(
                Vector3.Lerp(from.position, to.position, t),
                Mathf.Lerp(from.orthoSize, to.orthoSize, t),
                Mathf.Lerp(from.fov, to.fov, t),
                to.perspective);
        }
    }

    public struct CamContext
    {
        public Transform stateTransform;
        public Vector2 targetPosition;
        public Vector2 targetVelocity;
        public Vector2 viewHalfSize;
        public float deltaTime;
    }

    /// <summary>
    /// a state's own memory between frames. it lives on the state, not the preset, so one preset can be shared by any number of states.
    /// the room fields are for RoomSnap, and the vector look-ahead is for TopDown, which leans in any direction instead of just left/right.
    /// </summary>
    public class CamRuntime
    {
        public Vector2 position;
        public Vector2 focus;
        public Vector2 smoothVelocity;
        public float lookAhead;
        public float lookAheadVelocity;
        public Vector2 lookAheadVector;
        public Vector2 lookAheadVectorVelocity;
        public Vector2 lastTargetPosition;
        public bool hasLastTarget;

        public CamBounds currentRoom;
        public bool roomSliding;
        public Vector2 roomSlideFrom;
        public float roomSlideTimer;

        public void Reset(Vector2 cameraPosition, Vector2 targetPosition)
        {
            position = cameraPosition;
            focus = targetPosition;
            smoothVelocity = Vector2.zero;
            lookAhead = 0f;
            lookAheadVelocity = 0f;
            lookAheadVector = Vector2.zero;
            lookAheadVectorVelocity = Vector2.zero;
            lastTargetPosition = targetPosition;
            hasLastTarget = false;

            currentRoom = null;
            roomSliding = false;
            roomSlideTimer = 0f;
        }
    }

    [Serializable]
    public struct CamBlend
    {
        [Min(0f)] public float duration;
        public Ease ease;

        public CamBlend(float duration, Ease ease)
        {
            this.duration = duration;
            this.ease = ease;
        }

        public static CamBlend Cut => new CamBlend(0f, Ease.Linear);
    }
}