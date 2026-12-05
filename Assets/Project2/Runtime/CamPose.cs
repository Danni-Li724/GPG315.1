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

        // the perspective flag takes the destination's value straight away, so the projection switch starts with the blend instead of waiting for it to finish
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

    public class CamRuntime
    {
        public Vector2 position;
        public Vector2 focus;
        public Vector2 smoothVelocity;
        public float lookAhead;
        public float lookAheadVelocity;
        public Vector2 lastTargetPosition;
        public bool hasLastTarget;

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