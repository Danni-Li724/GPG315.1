using UnityEditor;
using UnityEngine;

namespace SoloCamera
{
    /// <summary>
    /// the state's inspector: target, behaviour (with the preset's settings inline), framing with the projection switch, bounds, blend and preview buttons.
    /// creating presets and bounds goes through SoloCamSetupService so naming and undo match everywhere else.
    /// </summary>
    [CustomEditor(typeof(SoloCamState))]
    public class SoloCamStateEditor : Editor
    {
        static readonly string[] ProjectionLabels = { "Orthographic", "Perspective" };

        SerializedProperty targetProperty;
        SerializedProperty behaviourProperty;
        SerializedProperty orthoSizeProperty;
        SerializedProperty perspectiveProperty;
        SerializedProperty fovProperty;
        SerializedProperty matchFramingProperty;
        SerializedProperty distanceProperty;
        SerializedProperty boundsProperty;
        SerializedProperty overrideBlendProperty;
        SerializedProperty blendProperty;

        Editor presetEditor;

        // these strings have to match the field names in SoloCamState exactly, or FindProperty quietly returns null
        void OnEnable()
        {
            targetProperty = serializedObject.FindProperty("target");
            behaviourProperty = serializedObject.FindProperty("behaviour");
            orthoSizeProperty = serializedObject.FindProperty("orthoSize");
            perspectiveProperty = serializedObject.FindProperty("perspective");
            fovProperty = serializedObject.FindProperty("fieldOfView");
            matchFramingProperty = serializedObject.FindProperty("matchFraming");
            distanceProperty = serializedObject.FindProperty("perspectiveDistance");
            boundsProperty = serializedObject.FindProperty("bounds");
            overrideBlendProperty = serializedObject.FindProperty("overrideBlend");
            blendProperty = serializedObject.FindProperty("blend");
        }

        void OnDisable()
        {
            if (presetEditor != null)
                DestroyImmediate(presetEditor);
        }

        public override bool RequiresConstantRepaint()
        {
            return Application.isPlaying;
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            var state = (SoloCamState)target;

            if (SoloCamGUI.Section("Target", "State.Target"))
                DrawTarget();

            if (SoloCamGUI.Section("Behaviour", "State.Behaviour"))
                DrawBehaviour(state);

            if (SoloCamGUI.Section("Framing", "State.Framing"))
                DrawFraming();

            if (SoloCamGUI.Section("Bounds", "State.Bounds"))
                DrawBounds(state);

            if (SoloCamGUI.Section("Blend In", "State.Blend"))
            {
                EditorGUILayout.PropertyField(overrideBlendProperty, new GUIContent("Override Default"));

                using (new EditorGUI.DisabledScope(!overrideBlendProperty.boolValue))
                {
                    EditorGUILayout.PropertyField(blendProperty.FindPropertyRelative("duration"));
                    EditorGUILayout.PropertyField(blendProperty.FindPropertyRelative("ease"));
                }
            }

            serializedObject.ApplyModifiedProperties();

            if (SoloCamGUI.Section("Preview", "State.Preview"))
                DrawPreview(state);
        }

        void DrawTarget()
        {
            if (!SoloCamGUI.PropertyWithButton(targetProperty, "Find Player", 80f))
                return;

            var player = SoloCamSetupService.FindPlayer();

            if (player != null)
                targetProperty.objectReferenceValue = player;
            else
                Debug.LogWarning("solocam: nothing tagged Player in the scene");
        }

        void DrawBehaviour(SoloCamState state)
        {
            if (SoloCamGUI.PropertyWithButton(behaviourProperty, "New"))
                ShowNewPresetMenu(state);

            var preset = behaviourProperty.objectReferenceValue;

            if (preset == null)
            {
                EditorGUILayout.HelpBox("drag a behaviour preset in, or press New", MessageType.Warning);
                return;
            }

            CreateCachedEditor(preset, null, ref presetEditor);

            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            presetEditor.OnInspectorGUI();
            EditorGUILayout.LabelField("editing a preset changes every state that uses it", EditorStyles.miniLabel);
            EditorGUILayout.EndVertical();
        }

        // a two-button toolbar reads clearer than a checkbox called "perspective", and only the settings that matter for each mode show up
        void DrawFraming()
        {
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.PrefixLabel("Projection");
            var current = perspectiveProperty.boolValue ? 1 : 0;
            var picked = GUILayout.Toolbar(current, ProjectionLabels);
            EditorGUILayout.EndHorizontal();

            if (picked != current)
                perspectiveProperty.boolValue = picked == 1;

            EditorGUILayout.PropertyField(orthoSizeProperty, new GUIContent("Size"));

            if (!perspectiveProperty.boolValue)
                return;

            EditorGUILayout.PropertyField(fovProperty, new GUIContent("Field Of View"));
            EditorGUILayout.PropertyField(matchFramingProperty, new GUIContent("Match Framing", "keeps the same view of the level as orthographic by moving the camera back"));

            if (!matchFramingProperty.boolValue)
                EditorGUILayout.PropertyField(distanceProperty, new GUIContent("Distance"));
        }

        void ShowNewPresetMenu(SoloCamState state)
        {
            var menu = new GenericMenu();

            for (var i = 0; i < SoloCamSetupService.BehaviourTypes.Length; i++)
            {
                var type = SoloCamSetupService.BehaviourTypes[i];

                menu.AddItem(new GUIContent(SoloCamSetupService.BehaviourNames[i]), false, () =>
                {
                    var preset = SoloCamSetupService.CreatePreset(type);
                    Undo.RecordObject(state, "Assign Preset");
                    state.Behaviour = preset;
                    PrefabUtility.RecordPrefabInstancePropertyModifications(state);
                });
            }

            menu.ShowAsContext();
        }

        void DrawBounds(SoloCamState state)
        {
            if (!SoloCamGUI.PropertyWithButton(boundsProperty, "Create"))
                return;

            var cam = Camera.main;
            var aspect = cam != null ? cam.aspect : 16f / 9f;
            var bounds = SoloCamSetupService.CreateBounds(state.PreviewPose(aspect, 0f).position, false);
            boundsProperty.objectReferenceValue = bounds;
        }

        void DrawPreview(SoloCamState state)
        {
            using (new EditorGUI.DisabledScope(Application.isPlaying))
            {
                if (GUILayout.Button("Snap Main Camera Here"))
                    SnapMainCamera(state);
            }

            SoloCamGUI.PlayModeOnly(() =>
            {
                var brain = SoloCam.Brain;
                var isLive = brain != null && brain.Live == state;
                EditorGUILayout.LabelField(isLive ? "this state is live" : "not live right now", EditorStyles.miniLabel);

                EditorGUILayout.BeginHorizontal();

                if (GUILayout.Button("Switch To"))
                    SoloCam.SwitchTo(state);

                if (GUILayout.Button("Release"))
                    SoloCam.Release(state);

                EditorGUILayout.EndHorizontal();
            });
        }

        // moves the real main camera to this state's framing, including switching it to perspective and backing it off if the state wants that
        static void SnapMainCamera(SoloCamState state)
        {
            var cam = Camera.main;

            if (cam == null)
            {
                Debug.LogWarning("solocam: no camera tagged MainCamera");
                return;
            }

            Undo.RecordObjects(new Object[] { cam.transform, cam }, "Snap Camera To State");

            var z = cam.transform.position.z > -0.5f ? -10f : cam.transform.position.z;
            var pose = state.PreviewPose(cam.aspect, z);

            cam.transform.position = pose.position;
            cam.orthographic = !pose.perspective;
            cam.orthographicSize = pose.orthoSize;
            cam.fieldOfView = pose.fov;
        }
    }
}