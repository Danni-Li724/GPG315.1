using UnityEngine;

namespace SoloCamera
{
    /// <summary>
    /// rounds the camera position to whole pixels so pixel art doesn't shimmer as the camera moves.
    /// the brain only uses it when its Pixel Snap toggle is on and the camera is fully orthographic.
    /// </summary>
    public static class PixelSnap
    {
        public static Vector3 Snap(Vector3 position, float pixelsPerUnit)
        {
            if (pixelsPerUnit <= 0f)
                return position;

            var unit = 1f / pixelsPerUnit;
            return new Vector3(Mathf.Round(position.x / unit) * unit, Mathf.Round(position.y / unit) * unit, position.z);
        }
    }
}