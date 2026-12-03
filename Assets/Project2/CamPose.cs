using System;
using UnityEngine;

namespace SoloCamera
{
    /// <summary>
    /// a snapshot of where the camera should be this frame and how zoomed it is.
    /// states hand one of these to the brain, and blending is just lerping between two of them.
    /// </summary>
    public struct CamPose
    {
        public Vector3 position;
        public float orthoSize;

        public CamPose(Vector3 position, float orthoSize)
        {
            this.position = position;
            this.orthoSize = orthoSize;
        }

        public static CamPose Lerp(CamPose from, CamPose to, float t)
        {
            return new CamPose(Vector3.Lerp(from.position, to.position, t), Mathf.Lerp(from.orthoSize, to.orthoSize, t));
        }
    }

    /// <summary>
    /// everything a behaviour gets told each frame, packed together so adding a new value later doesn't change every behaviour's signature.
    /// </summary>
    public struct CamContext
    {
        public Transform stateTransform;
        public Vector2 targetPosition;
        public Vector2 targetVelocity;
        public Vector2 viewHalfSize;
        public float deltaTime;
    }

    /// <summary>
    /// a state's own memory between frames (where it was, smoothing speeds, dead zone centre, look-ahead).
    /// it lives on the state, not the preset, which is why one preset asset can be shared by any number of states without them messing each other up.
    /// </summary>
    public class CamRuntime
    {
        public Vector2 position;
        public Vector2 focus;
        public Vector2 smoothVelocity;
        public float lookAhead;
        public float lookAheadVelocity;
        public Vector2 lastTargetPosition;
        public bool hasLastTarget;

        // called when the state goes live, so it starts from wherever the camera already is instead of snapping
        public void Reset(Vector2 cameraPosition, Vector2 targetPosition)
        {
            position = cameraPosition;
            focus = targetPosition;
            smoothVelocity = Vector2.zero;
            lookAhead = 0f;
            lookAheadVelocity = 0f;
            lastTargetPosition = targetPosition;
            hasLastTarget = false;
        }
    }

    /// <summary>
    /// how long a switch between states takes and which curve it uses, shows up as two fields in the inspector.
    /// </summary>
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