using UnityEngine;

namespace SoloCamera.Explorations
{
    /// <summary>
    /// just holds a rectangle so HandlesTestEditor has something to drag around in the scene view.
    /// the rect is stored relative to this object, the same way CamBounds will store its rect, so moving the object moves the box with it.
    /// </summary>
    public class HandlesTestTarget : MonoBehaviour
    {
        // x and y are the bottom-left corner relative to this object, width and height are the size
        public Rect rect = new Rect(-4f, -2.5f, 8f, 5f);

        // the rect in world space, here I add the object's position so the editor and gizmos both work from the same numbers
        public Rect WorldRect => new Rect(rect.position + (Vector2)transform.position, rect.size);

        // a faint yellow outline that's always visible, the editor draws the brighter draggable version when it's selected
        void OnDrawGizmos()
        {
            var world = WorldRect;
            Gizmos.color = new Color(1f, 0.8f, 0.2f, 0.4f);
            Gizmos.DrawWireCube(world.center, world.size);
        }
    }
}