using System.Linq;
using UnityEditor;
using UnityEngine;

namespace SoloCamera
{
    /// <summary>
    /// the brain's inspector: settings grouped into sections, a fix button when there's no start state, pixel snap settings,
    /// and a live preview in play mode with test buttons for shake, zoom, projection and the stack, all calling the same SoloCam api game code uses.
    /// </summary>
    [CustomEditor(typeof(SoloCamBrain))]
    public class SoloCamBrainEditor : Editor
    {
        const string TestShakeKey = "SoloCamera.TestShakePreset";

        SerializedProperty startState;
        SerializedProperty blendDuration;
        SerializedProperty blendEase;
        SerializedProperty ignoreTimeScale;
        SerializedProperty pixelSnap;
        SerializedProperty pixelsPerUnit;
        SerializedProperty logStateChanges;

        ShakePreset testShake;

        void OnEnable()
        {
            startState = serializedObject.FindProperty("startState");
            var defaultBlend = serializedObject.FindProperty("defaultBlend");
            blendDuration = defaultBlend.FindPropertyRelative("duration");
            blendEase = defaultBlend.FindPropertyRelative("ease");
            ignoreTimeScale = serializedObject.FindProperty("ignoreTimeScale");
            pixelSnap = serializedObject.FindProperty("pixelSnap");
            pixelsPerUnit = serializedObject.FindProperty("pixelsPerUnit");
            logStateChanges = serializedObject.FindProperty("logStateChanges");

            var guid = EditorPrefs.GetString(TestShakeKey, "");
            if (!string.IsNullOrEmpty(guid))
                testShake = AssetDatabase.LoadAssetAtPath<ShakePreset>(AssetDatabase.GUIDToAssetPath(guid));
        }

        public override bool RequiresConstantRepaint()
        {
            return Application.isPlaying;
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            var brain = (SoloCamBrain)target;
            var hasPixelPerfect = brain.GetComponent("PixelPerfectCamera") is Behaviour pixelPerfect && pixelPerfect.enabled;

            if (hasPixelPerfect)
                EditorGUILayout.HelpBox("a Pixel Perfect Camera is on this object, it controls the size so zoom is turned off", MessageType.Info);

            if (SoloCamGUI.Section("Start", "Brain.Start"))
            {
                EditorGUILayout.PropertyField(startState);

                if (startState.objectReferenceValue == null &&
                    SoloCamGUI.HelpWithButton("no start state, the camera won't move", MessageType.Warning, "Find"))
                {
                    var found = FindAnyObjectByType<SoloCamState>();

                    if (found != null)
                        startState.objectReferenceValue = found;
                    else
                        Debug.LogWarning("solocam: no SoloCamState in the scene yet, add one from the setup window");
                }
            }

            if (SoloCamGUI.Section("Default Blend", "Brain.Blend"))
            {
                EditorGUILayout.PropertyField(blendDuration, new GUIContent("Duration"));
                EditorGUILayout.PropertyField(blendEase, new GUIContent("Ease"));
            }

            if (SoloCamGUI.Section("Timing", "Brain.Timing"))
                EditorGUILayout.PropertyField(ignoreTimeScale);

            if (SoloCamGUI.Section("Pixel Snap", "Brain.PixelSnap"))
            {
                EditorGUILayout.PropertyField(pixelSnap, new GUIContent("Enabled"));

                using (new EditorGUI.DisabledScope(!pixelSnap.boolValue))
                    EditorGUILayout.PropertyField(pixelsPerUnit, new GUIContent("Pixels Per Unit", "should match your sprites' pixels per unit"));

                // both snapping at once doubles up and can cause jitter, the pixel perfect camera already does this
                if (pixelSnap.boolValue && hasPixelPerfect &&
                    SoloCamGUI.HelpWithButton("the Pixel Perfect Camera already snaps, having both on can jitter", MessageType.Warning, "Turn Off"))
                {
                    pixelSnap.boolValue = false;
                }
            }

            if (SoloCamGUI.Section("Debug", "Brain.Debug", false))
                EditorGUILayout.PropertyField(logStateChanges, new GUIContent("Log State Changes"));

            serializedObject.ApplyModifiedProperties();

            if (SoloCamGUI.Section("Live Preview", "Brain.Live"))
                SoloCamGUI.PlayModeOnly(() => DrawLivePreview(brain));
        }

        void DrawLivePreview(SoloCamBrain brain)
        {
            var live = brain.Live != null ? brain.Live.name : "none";
            var stack = string.Join(" > ", brain.Stack.Select(s => s != null ? s.name : "(missing)"));
            var zoom = brain.ZoomBlocked ? "off" : $"x{brain.ZoomMultiplier:0.00}";
            var projection = $"{(brain.IsPerspective ? "perspective" : "orthographic")}{(brain.HasPerspectiveOverride ? " (override)" : "")} · mix {brain.ProjectionMix:0.00}";

            EditorGUILayout.HelpBox($"live: {live} · blend {brain.BlendProgress * 100f:0}%\nstack: {stack}\nzoom: {zoom} · shakes running: {brain.ShakeCount}\nprojection: {projection}", MessageType.None);

            DrawShakeButtons();
            DrawZoomButtons(brain);
            DrawProjectionButtons(brain);

            using (new EditorGUI.DisabledScope(brain.Stack.Count <= 1))
            {
                if (GUILayout.Button("Return To Previous"))
                    SoloCam.ReturnToPrevious();
            }
        }

        void DrawShakeButtons()
        {
            EditorGUI.BeginChangeCheck();
            testShake = (ShakePreset)EditorGUILayout.ObjectField("Test Shake", testShake, typeof(ShakePreset), false);

            if (EditorGUI.EndChangeCheck())
                EditorPrefs.SetString(TestShakeKey, testShake != null ? AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(testShake)) : "");

            EditorGUILayout.BeginHorizontal();

            if (GUILayout.Button(testShake != null ? "Shake" : "Quick Shake"))
            {
                if (testShake != null)
                    SoloCam.Shake(testShake);
                else
                    SoloCam.Shake(0.3f, 0.3f);
            }

            if (GUILayout.Button("Stop Shakes"))
                SoloCam.StopShakes();

            EditorGUILayout.EndHorizontal();
        }

        static void DrawZoomButtons(SoloCamBrain brain)
        {
            using (new EditorGUI.DisabledScope(brain.ZoomBlocked))
            {
                EditorGUILayout.BeginHorizontal();

                if (GUILayout.Button("Zoom In"))
                    SoloCam.ZoomTo(brain.ZoomTarget * 0.8f);

                if (GUILayout.Button("Zoom Out"))
                    SoloCam.ZoomTo(brain.ZoomTarget * 1.25f);

                if (GUILayout.Button("Reset Zoom"))
                    SoloCam.ResetZoom();

                EditorGUILayout.EndHorizontal();
            }
        }

        static void DrawProjectionButtons(SoloCamBrain brain)
        {
            EditorGUILayout.BeginHorizontal();

            if (GUILayout.Button("Toggle Perspective"))
                SoloCam.ToggleProjection(0.6f);

            using (new EditorGUI.DisabledScope(!brain.HasPerspectiveOverride))
            {
                if (GUILayout.Button("Clear Override"))
                    SoloCam.ClearPerspectiveOverride(0.6f);
            }

            EditorGUILayout.EndHorizontal();
        }
    }
}