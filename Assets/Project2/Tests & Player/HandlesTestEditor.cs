using UnityEditor;
using UnityEngine;

namespace SoloCamera.Explorations
{
    /// <summary>
    /// two draggable corners on HandlesTestTarget's rect, with undo and snapping.
    /// it's the building block for CamBoundsEditor (dragging bounds edges) and CamPathEditor (dragging waypoints) later on.
    /// </summary>
    [CustomEditor(typeof(HandlesTestTarget))]
    public class HandlesTestEditor : Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            EditorGUILayout.HelpBox("drag the corner squares in the scene view, hold ctrl to snap", MessageType.Info);
        }

        // OnSceneGUI runs every time the scene view redraws while this object is selected, so it's immediate mode just like OnGUI
        void OnSceneGUI()
        {
            var box = (HandlesTestTarget)target;
            var origin = (Vector2)box.transform.position;
            var world = box.WorldRect;

            Handles.DrawSolidRectangleWithOutline(world, new Color(1f, 0.8f, 0.2f, 0.06f), new Color(1f, 0.8f, 0.2f, 1f));
            Handles.color = new Color(1f, 0.8f, 0.2f, 1f);

            // here I move each corner separately so I can see how dragging one side keeps the opposite side where it is
            var newMin = DragCorner(world.min);
            var newMax = DragCorner(world.max);

            if (newMin != world.min || newMax != world.max)
            {
                // undo has to be recorded before the value changes, otherwise ctrl+z has nothing to go back to
                Undo.RecordObject(box, "Move Rect Corner");

                // stops the corners crossing over, which would flip the rect and give it negative size
                newMin = Vector2.Min(newMin, newMax - Vector2.one * 0.1f);

                box.rect = Rect.MinMaxRect(newMin.x - origin.x, newMin.y - origin.y, newMax.x - origin.x, newMax.y - origin.y);
            }

            Handles.Label(new Vector3(world.xMin, world.yMax + HandleUtility.GetHandleSize(world.max) * 0.3f, 0f), $"{world.width:0.0} x {world.height:0.0}");
        }

        // one draggable square, the change check is how IMGUI tells me the mouse actually moved this handle this frame
        static Vector2 DragCorner(Vector2 corner)
        {
            var position = new Vector3(corner.x, corner.y, 0f);

            // GetHandleSize keeps the square the same size on screen however far the scene view is zoomed
            var size = HandleUtility.GetHandleSize(position) * 0.08f;

            EditorGUI.BeginChangeCheck();
            var moved = Handles.FreeMoveHandle(position, size, EditorSnapSettings.move, Handles.RectangleHandleCap);

            return EditorGUI.EndChangeCheck() ? new Vector2(moved.x, moved.y) : corner;
        }
    }
}