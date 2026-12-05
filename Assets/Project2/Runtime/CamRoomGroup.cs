using System.Collections.Generic;
using UnityEngine;

namespace SoloCamera
{
    /// <summary>
    /// a parent object whose child CamBounds are the rooms for RoomSnap. it lives on the state's object or as a child of it.
    /// the room list is only rebuilt when children change, not every frame.
    /// </summary>
    [AddComponentMenu("SoloCam/Cam Room Group")]
    public class CamRoomGroup : MonoBehaviour
    {
        readonly List<CamBounds> rooms = new List<CamBounds>();
        bool dirty = true;

        public IReadOnlyList<CamBounds> Rooms
        {
            get
            {
                Refresh();
                return rooms;
            }
        }

        void OnEnable()
        {
            dirty = true;
        }

        void OnTransformChildrenChanged()
        {
            dirty = true;
        }

        public CamBounds RoomAt(Vector2 point)
        {
            Refresh();

            foreach (var room in rooms)
            {
                if (room != null && room.isActiveAndEnabled && room.Contains(point))
                    return room;
            }

            return null;
        }

        // the group's own object isn't a room, so anything on it gets left out
        void Refresh()
        {
            if (!dirty)
                return;

            rooms.Clear();
            GetComponentsInChildren(false, rooms);
            rooms.RemoveAll(room => room.gameObject == gameObject);
            dirty = false;
        }

        // teal outlines for every room, so gaps and overlaps are easy to spot
        void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.36f, 0.85f, 0.75f, 0.6f);

            foreach (var room in GetComponentsInChildren<CamBounds>())
            {
                if (room.gameObject == gameObject)
                    continue;

                var rect = room.WorldRect;
                Gizmos.DrawWireCube(rect.center, rect.size);
            }
        }
    }
}