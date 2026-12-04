using System.Linq;
using UnityEditor;
using UnityEngine;

namespace SoloCamera
{
    /// <summary>
    /// the brain's inspector: settings grouped into sections, a fix button when there's no start state,
    /// and a live preview in play mode with test buttons for shake, zoom and the stack, all calling the same SoloCam api game code uses.
    /// </summary>
    [CustomEditor(typeof(SoloCamBrain))]
    public class SoloCamBrainEditor : Editor
    {
        const string TestShakeKey = "SoloCamera.TestShakePreset";

        SerializedProperty startState;
        SerializedProperty blendDuration;
        SerializedProperty blendEase;
        SerializedProperty ignoreTimeScale;

        ShakePreset testShake;

        void OnEnable()
        {
            startState = serializedObject.FindProperty("startState");
            var defaultBlend = serializedObject.FindProperty("defaultBlend");
            blendDuration = defaultBlend.FindPropertyRelative("duration");
            blendEase = defaultBlend.FindPropertyRelative("ease");
            ignoreTimeScale = serializedObject.FindProperty("ignoreTimeScale");

            // the test shake isn't part of the brain, so here I remember it per machine by its guid instead of saving it into the scene
            var guid = EditorPrefs.GetString("SoloCamera.TestShake", "");
            if (!string.IsNullOrEmpty(guid))
                testShake = AssetDatabase.LoadAssetAtPath<ShakePreset>(AssetDatabase.GUIDToAssetPath(guid));
        }

        // keeps the live readout updating every frame while playing instead of only when the mouse moves over it
        public override bool RequiresConstantRepaint()
        {
            return Application.isPlaying;
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            var brain = (SoloCamBrain)target;

            if (brain.GetComponent("PixelPerfectCamera") is Behaviour pixelPerfect && pixelPerfect.enabled)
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

            serializedObject.ApplyModifiedProperties();

            if (SoloCamGUI.Section("Live Preview", "Brain.Live"))
                SoloCamGUI.PlayModeOnly(() => DrawLivePreview(brain));
        }

        void DrawLivePreview(SoloCamBrain brain)
        {
            var live = brain.Live != null ? brain.Live.name : "none";
            var stack = string.Join(" > ", brain.Stack.Select(s => s != null ? s.name : "(missing)"));
            var zoom = brain.ZoomBlocked ? "off" : $"x{brain.ZoomMultiplier:0.00}";

            EditorGUILayout.HelpBox($"live: {live} · blend {brain.BlendProgress * 100f:0}%\nstack: {stack}\nzoom: {zoom} · shakes running: {brain.ShakeCount}", MessageType.None);

            DrawShakeButtons();
            DrawZoomButtons(brain);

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

            // with no preset picked it still works, it just uses the quick strength/duration version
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

        // zoom in and out work from the target, not the current value, so clicking a few times quickly keeps adding up.
        // these won't do anything until zoom is filled in, the buttons are here so the layout is ready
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
    }
}