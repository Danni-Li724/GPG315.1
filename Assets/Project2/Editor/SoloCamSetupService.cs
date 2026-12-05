using System;
using UnityEditor;
using UnityEngine;

namespace SoloCamera
{
    /// <summary>
    /// everything that creates things in the scene or project, in one place: the setup window, menus, inspectors and scene check fixes all call this.
    /// every object it makes goes through Undo, so ctrl+z removes it, and it gets selected so it's easy to find.
    /// </summary>
    public static class SoloCamSetupService
    {
        public const string PresetsFolder = "Assets/Project2/SoloCamera Presets";

        // the dropdown names and the behaviour types line up by index
        public static readonly string[] BehaviourNames = { "Follow", "Side Scroll", "Top Down", "Fixed", "Room Snap" };

        public static readonly Type[] BehaviourTypes =
        {
            typeof(FollowBehaviour),
            typeof(SideScrollBehaviour),
            typeof(TopDownBehaviour),
            typeof(FixedBehaviour),
            typeof(RoomSnapBehaviour)
        };

        public static SoloCamBrain SetUpMainCamera()
        {
            var cam = Camera.main;

            if (cam == null)
            {
                var cameraObject = new GameObject("Main Camera") { tag = "MainCamera" };
                Undo.RegisterCreatedObjectUndo(cameraObject, "Create Main Camera");
                cam = cameraObject.AddComponent<Camera>();
            }

            Undo.RecordObject(cam, "Set Up SoloCam");
            cam.orthographic = true;

            if (cam.transform.position.z > -0.5f)
            {
                Undo.RecordObject(cam.transform, "Set Up SoloCam");
                var position = cam.transform.position;
                cam.transform.position = new Vector3(position.x, position.y, -10f);
            }

            var brain = cam.GetComponent<SoloCamBrain>();
            if (brain == null)
                brain = Undo.AddComponent<SoloCamBrain>(cam.gameObject);

            if (brain.StartState == null)
            {
                var state = UnityEngine.Object.FindAnyObjectByType<SoloCamState>();
                if (state == null)
                    state = CreateState(typeof(SideScrollBehaviour), false);

                Undo.RecordObject(brain, "Set Up SoloCam");
                brain.StartState = state;
            }

            Select(brain.gameObject);
            return brain;
        }

        // room snap states get a room group made with them, since they don't work without one
        public static SoloCamState CreateState(Type behaviourType, bool select = true)
        {
            var go = NewObject("CamState_" + NameFor(behaviourType));
            var state = go.AddComponent<SoloCamState>();
            state.Behaviour = FindOrCreatePreset(behaviourType);
            state.Target = FindPlayer();

            if (behaviourType == typeof(RoomSnapBehaviour))
                CreateRoomGroupFor(state, false);

            if (select)
                Select(go);

            return state;
        }

        public static CamBehaviour FindOrCreatePreset(Type behaviourType)
        {
            var guids = AssetDatabase.FindAssets("t:" + behaviourType.Name);

            if (guids.Length > 0)
                return AssetDatabase.LoadAssetAtPath<CamBehaviour>(AssetDatabase.GUIDToAssetPath(guids[0]));

            return CreatePreset(behaviourType);
        }

        public static CamBehaviour CreatePreset(Type behaviourType)
        {
            EnsurePresetsFolder();

            var preset = (CamBehaviour)ScriptableObject.CreateInstance(behaviourType);
            var path = AssetDatabase.GenerateUniqueAssetPath($"{PresetsFolder}/{DefaultPresetName(behaviourType)}.asset");
            AssetDatabase.CreateAsset(preset, path);
            AssetDatabase.SaveAssets();
            return preset;
        }

        public static void CreateDefaultPresets()
        {
            EnsurePresetsFolder();

            foreach (var type in BehaviourTypes)
            {
                if (AssetDatabase.FindAssets("t:" + type.Name).Length == 0)
                    CreatePreset(type);
            }

            CreateShakeIfMissing("Shake_Light", 0.1f, 25f, 0.2f, 0f);
            CreateShakeIfMissing("Shake_HeavyHit", 0.35f, 20f, 0.4f, 1.5f);
            CreateShakeIfMissing("Shake_Explosion", 0.6f, 15f, 0.8f, 3f);

            AssetDatabase.SaveAssets();
            PingPresetsFolder();
        }

        static void CreateShakeIfMissing(string presetName, float amplitude, float frequency, float duration, float rotationDegrees)
        {
            var path = $"{PresetsFolder}/{presetName}.asset";

            if (AssetDatabase.LoadAssetAtPath<ShakePreset>(path) != null)
                return;

            var preset = ScriptableObject.CreateInstance<ShakePreset>();
            preset.Configure(amplitude, frequency, duration, rotationDegrees);
            AssetDatabase.CreateAsset(preset, path);
        }

        public static void PingPresetsFolder()
        {
            EnsurePresetsFolder();
            EditorGUIUtility.PingObject(AssetDatabase.LoadAssetAtPath<DefaultAsset>(PresetsFolder));
        }

        public static CamBounds CreateBounds(Vector3? centre = null, bool select = true)
        {
            var go = NewObject("CamBounds");

            if (centre.HasValue)
                go.transform.position = new Vector3(centre.Value.x, centre.Value.y, 0f);

            var bounds = go.AddComponent<CamBounds>();
            var size = ScreenSize() * 2f;
            bounds.LocalRect = new Rect(-size * 0.5f, size);

            if (select)
                Select(go);

            return bounds;
        }

        public static CamZone CreateZone(SoloCamState targetState)
        {
            var go = NewObject("CamZone");

            var box = go.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = new Vector2(4f, 4f);

            var zone = go.AddComponent<CamZone>();
            zone.TargetState = targetState;

            Select(go);
            return zone;
        }

        // a whole room setup in one go: a room snap state with a group and two screen-sized rooms side by side
        public static CamRoomGroup CreateRoomGroup()
        {
            var state = CreateState(typeof(RoomSnapBehaviour), false);
            var group = state.GetComponentInChildren<CamRoomGroup>();
            Select(group.gameObject);
            return group;
        }

        public static CamRoomGroup CreateRoomGroupFor(SoloCamState state, bool select = true)
        {
            var existing = state.GetComponentInChildren<CamRoomGroup>();
            if (existing != null)
                return existing;

            var go = new GameObject("CamRooms");
            Undo.RegisterCreatedObjectUndo(go, "Create Room Group");
            go.transform.SetParent(state.transform, false);

            var group = go.AddComponent<CamRoomGroup>();
            AddRoomToGroup(group, false);
            AddRoomToGroup(group, false);

            if (select)
                Select(go);

            return group;
        }

        // new rooms are screen-sized and go to the right of the last one, so they line up edge to edge
        public static CamBounds AddRoomToGroup(CamRoomGroup group, bool select = true)
        {
            if (group == null)
            {
                Debug.LogWarning("solocam: select a CamRoomGroup, one of its rooms, or a room snap state first");
                return null;
            }

            var size = ScreenSize();
            var existing = group.GetComponentsInChildren<CamBounds>();
            var position = group.transform.position;

            if (existing.Length > 0)
            {
                var lastRect = existing[existing.Length - 1].WorldRect;
                position = new Vector3(lastRect.xMax + size.x * 0.5f, lastRect.center.y, 0f);
            }

            var go = new GameObject(GameObjectUtility.GetUniqueNameForSibling(group.transform, "Room"));
            Undo.RegisterCreatedObjectUndo(go, "Add Room");
            go.transform.SetParent(group.transform, false);
            go.transform.position = position;

            var room = go.AddComponent<CamBounds>();
            room.LocalRect = new Rect(-size * 0.5f, size);

            if (select)
                Select(go);

            return room;
        }

        public static Transform FindPlayer()
        {
            var player = GameObject.FindWithTag("Player");
            return player != null ? player.transform : null;
        }

        static Vector2 ScreenSize()
        {
            var cam = Camera.main;

            if (cam != null && cam.orthographic)
                return new Vector2(cam.orthographicSize * 2f * cam.aspect, cam.orthographicSize * 2f);

            return new Vector2(17.8f, 10f);
        }

        static GameObject NewObject(string baseName)
        {
            var go = new GameObject(GameObjectUtility.GetUniqueNameForSibling(null, baseName));
            go.transform.position = SceneViewCentre();
            Undo.RegisterCreatedObjectUndo(go, "Create " + baseName);
            return go;
        }

        static Vector3 SceneViewCentre()
        {
            var sceneView = SceneView.lastActiveSceneView;
            return sceneView != null ? new Vector3(sceneView.pivot.x, sceneView.pivot.y, 0f) : Vector3.zero;
        }

        static void Select(GameObject go)
        {
            Selection.activeGameObject = go;
            EditorGUIUtility.PingObject(go);
        }

        static void EnsurePresetsFolder()
        {
            if (AssetDatabase.IsValidFolder(PresetsFolder))
                return;

            var parts = PresetsFolder.Split('/');
            var current = parts[0];

            for (var i = 1; i < parts.Length; i++)
            {
                var next = current + "/" + parts[i];

                if (!AssetDatabase.IsValidFolder(next))
                    AssetDatabase.CreateFolder(current, parts[i]);

                current = next;
            }
        }

        static string NameFor(Type behaviourType)
        {
            return behaviourType.Name.Replace("Behaviour", "");
        }

        static string DefaultPresetName(Type behaviourType)
        {
            if (behaviourType == typeof(FixedBehaviour))
                return "Fixed_Point";

            if (behaviourType == typeof(SideScrollBehaviour))
                return "SideScroll_Platformer";

            return NameFor(behaviourType) + "_Default";
        }
    }
}