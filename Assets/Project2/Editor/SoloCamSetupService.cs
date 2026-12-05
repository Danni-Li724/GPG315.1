using System;
using UnityEditor;
using UnityEngine;

namespace SoloCamera
{
    /// <summary>
    /// everything that creates things in the scene or project, in one place: the inspectors use it now, and the setup window will later.
    /// every object it makes goes through Undo, so ctrl+z removes it, and it gets selected so it's easy to find.
    /// </summary>
    public static class SoloCamSetupService
    {
        public const string PresetsFolder = "Assets/Project2/SoloCamera Presets";

        public static readonly string[] BehaviourNames = { "Follow", "Fixed" };
        public static readonly Type[] BehaviourTypes = { typeof(FollowBehaviour), typeof(FixedBehaviour) };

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

            // a plain if instead of ??, because unity's "missing component" objects aren't real nulls and ?? doesn't see them
            var brain = cam.GetComponent<SoloCamBrain>();
            if (brain == null)
                brain = Undo.AddComponent<SoloCamBrain>(cam.gameObject);

            if (brain.StartState == null)
            {
                var state = UnityEngine.Object.FindAnyObjectByType<SoloCamState>();
                if (state == null)
                    state = CreateState(typeof(FollowBehaviour), false);

                Undo.RecordObject(brain, "Set Up SoloCam");
                brain.StartState = state;
            }

            Select(brain.gameObject);
            return brain;
        }

        public static SoloCamState CreateState(Type behaviourType, bool select = true)
        {
            var go = NewObject("CamState_" + NameFor(behaviourType));
            var state = go.AddComponent<SoloCamState>();
            state.Behaviour = FindOrCreatePreset(behaviourType);
            state.Target = FindPlayer();

            if (select)
                Select(go);

            return state;
        }

        // reuses an existing preset of that type if there is one, so the project doesn't fill up with copies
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

        // one of each behaviour plus three shakes from gentle to big, anything that already exists is left alone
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

        // sized to twice the main camera's view so there's room to move, centred wherever the scene view is looking unless told otherwise
        public static CamBounds CreateBounds(Vector3? centre = null, bool select = true)
        {
            var go = NewObject("CamBounds");

            if (centre.HasValue)
                go.transform.position = new Vector3(centre.Value.x, centre.Value.y, 0f);

            var bounds = go.AddComponent<CamBounds>();
            var cam = Camera.main;
            var size = cam != null && cam.orthographic
                ? new Vector2(cam.orthographicSize * 2f * cam.aspect, cam.orthographicSize * 2f) * 2f
                : new Vector2(20f, 10f);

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

        public static Transform FindPlayer()
        {
            var player = GameObject.FindWithTag("Player");
            return player != null ? player.transform : null;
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

        // CreateFolder only makes one level at a time, so here I walk the path and make whatever's missing (same trick as sprite tools)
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
            return behaviourType == typeof(FixedBehaviour) ? "Fixed_Point" : NameFor(behaviourType) + "_Default";
        }
    }
}