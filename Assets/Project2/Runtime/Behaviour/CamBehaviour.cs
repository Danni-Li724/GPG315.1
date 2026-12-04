using UnityEngine;

namespace SoloCamera
{
    /// <summary>
    /// the base for every behaviour preset. a preset is an asset dragged into a state's Behaviour slot, so the same settings can be reused everywhere.
    /// presets only do maths, they never remember anything between frames (that's the state's CamRuntime) and never point at scene objects.
    /// </summary>
    public abstract class CamBehaviour : ScriptableObject
    {
        // false for behaviours like Fixed that don't follow anything, so the state doesn't complain about a missing target
        public virtual bool NeedsTarget => true;

        public abstract Vector2 Evaluate(CamContext context, CamRuntime runtime);

        // where the camera would roughly sit in edit mode, for the preview gizmo and Snap Main Camera Here
        public virtual Vector2 PreviewPosition(Transform stateTransform, Transform target)
        {
            return target != null ? (Vector2)target.position : (Vector2)stateTransform.position;
        }

        public virtual void DrawGizmos(Transform stateTransform, CamRuntime runtime)
        {
        }
    }
}