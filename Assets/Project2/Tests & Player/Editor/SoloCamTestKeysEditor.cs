using System;
using SoloCamera;
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(SoloCamTestKeys))]
public class SoloCamTestKeysEditor : Editor
{
    public override bool RequiresConstantRepaint()
    {
        return Application.isPlaying;
    }

    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        var keys = (SoloCamTestKeys)target;
        var playing = Application.isPlaying;

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Test Actions", EditorStyles.boldLabel);

        if (!playing)
            EditorGUILayout.HelpBox("enter play mode to use these", MessageType.Info);

        using (new EditorGUI.DisabledScope(!playing))
        {
            Row(("Shake [1]", keys.QuickShake, true), ("Preset Shake [2]", keys.PresetShake, keys.HasShakePreset));
            Row(("Zoom In [3]", keys.ZoomIn, true), ("Reset Zoom [4]", keys.ResetZoom, true));
            Row(("Toggle Projection [5]", keys.ToggleProjection, true), ("Stop Shakes [0]", keys.StopShakes, true));
            Row(("Switch To Alt [6]", keys.SwitchToAlt, keys.HasAltState), ("Return To Previous [7]", keys.ReturnToPrevious, true));
        }

        if (playing)
            DrawStatus();
    }

    static void Row((string label, Action action, bool enabled) left, (string label, Action action, bool enabled) right)
    {
        EditorGUILayout.BeginHorizontal();
        Button(left);
        Button(right);
        EditorGUILayout.EndHorizontal();
    }

    static void Button((string label, Action action, bool enabled) button)
    {
        using (new EditorGUI.DisabledScope(!button.enabled))
        {
            if (GUILayout.Button(button.label, GUILayout.Height(24f)))
                button.action();
        }
    }

    static void DrawStatus()
    {
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Brain Status", EditorStyles.boldLabel);

        var brain = SoloCam.Brain;

        if (brain == null)
        {
            EditorGUILayout.HelpBox("no SoloCamBrain in the scene", MessageType.Warning);
            return;
        }

        EditorGUILayout.BeginVertical(EditorStyles.helpBox);
        EditorGUILayout.LabelField("Live", brain.Live != null ? brain.Live.name : "none");
        EditorGUILayout.LabelField("Stack", brain.Stack.Count.ToString());
        EditorGUILayout.LabelField("Blend", $"{brain.BlendProgress * 100f:0}%");
        EditorGUILayout.LabelField("Zoom", $"{brain.ZoomMultiplier:0.00} → {brain.ZoomTarget:0.00}");
        EditorGUILayout.LabelField("Shakes", brain.ShakeCount.ToString());
        EditorGUILayout.LabelField("Projection", brain.IsPerspective ? "Perspective" : "Orthographic");
        EditorGUILayout.EndVertical();
    }
}