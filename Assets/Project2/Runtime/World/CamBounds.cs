using UnityEngine;

namespace SoloCamera
{
    /// <summary>
    /// a rectangle the camera view has to stay inside, dragged around in the scene view with CamBoundsEditor's handles.
    /// SoloCamState calls Clamp on it every frame, and the rect is stored relative to this object so moving the object moves the bounds too.
    /// </summary>
    public class CamBounds : MonoBehaviour
    {
        [SerializeField] Rect rect = new Rect(-10f, -5f, 20f, 10f);
        [SerializeField] Color gizmoColour = new Color(1f, 0.8f, 0.2f, 1f);

        public Rect LocalRect
        {
            get => rect;
            set => rect = value;
        }

        public Color GizmoColour => gizmoColour;

        public Rect WorldRect => new Rect(rect.position + (Vector2)transform.position, rect.size);

        // keeps the whole view inside the rect, not just the centre point, which is why it needs the view's half size.
        // if the rect is smaller than the view on an axis there's no valid spot, so I just centre the camera on that axis
        public Vector2 Clamp(Vector2 centre, Vector2 viewHalfSize)
        {
            var world = WorldRect;

            var x = world.width <= viewHalfSize.x * 2f
                ? world.center.x
                : Mathf.Clamp(centre.x, world.xMin + viewHalfSize.x, world.xMax - viewHalfSize.x);

            var y = world.height <= viewHalfSize.y * 2f
                ? world.center.y
                : Mathf.Clamp(centre.y, world.yMin + viewHalfSize.y, world.yMax - viewHalfSize.y);

            return new Vector2(x, y);
        }

        public bool Contains(Vector2 point)
        {
            return WorldRect.Contains(point);
        }

        void OnDrawGizmos()
        {
            var world = WorldRect;
            Gizmos.color = new Color(gizmoColour.r, gizmoColour.g, gizmoColour.b, 0.35f);
            Gizmos.DrawWireCube(world.center, world.size);
        }
    }
}