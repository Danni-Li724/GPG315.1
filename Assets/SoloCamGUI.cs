using System;
using UnityEditor;
using UnityEngine;

namespace SoloCamera
{
    /// <summary>
    /// shared IMGUI bits so every SoloCam inspector looks the same: foldout sections that remember being open,
    /// help boxes with a fix button, and a wrapper for play-mode-only live preview areas.
    /// SoloCamBrainEditor is the first one using it, the state and bounds inspectors use it too.
    /// </summary>
    public static class SoloCamGUI
    {
        static GUIStyle sectionStyle;

        static GUIStyle SectionStyle => sectionStyle ??= new GUIStyle(EditorStyles.foldout) { fontStyle = FontStyle.Bold };

        // EditorPrefs remembers per machine whether each section is open, so collapsing one sticks after recompiling
        public static bool Section(string title, string key, bool openByDefault = true)
        {
            var prefKey = "SoloCamera.Section." + key;
            var open = EditorPrefs.GetBool(prefKey, openByDefault);

            EditorGUILayout.Space(4f);
            var nowOpen = EditorGUILayout.Foldout(open, title, true, SectionStyle);

            if (nowOpen != open)
                EditorPrefs.SetBool(prefKey, nowOpen);

            return nowOpen;
        }

        // the "here's what's wrong, here's a button that fixes it" pattern, returns true on the frame the button is clicked
        public static bool HelpWithButton(string message, MessageType type, string buttonText)
        {
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.HelpBox(message, type);
            var clicked = GUILayout.Button(buttonText, GUILayout.Width(70f), GUILayout.Height(38f));
            EditorGUILayout.EndHorizontal();
            return clicked;
        }

        // live preview buttons only make sense while the game is running, so outside play mode this just shows a hint
        public static void PlayModeOnly(Action draw)
        {
            if (!Application.isPlaying)
            {
                EditorGUILayout.LabelField("live preview works in play mode", EditorStyles.miniLabel);
                return;
            }

            draw?.Invoke();
        }

        // a property with a small button on the end, like "Find Player" next to a target or "Create" next to bounds
        public static bool PropertyWithButton(SerializedProperty property, string buttonText, float buttonWidth = 70f)
        {
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.PropertyField(property);
            var clicked = GUILayout.Button(buttonText, GUILayout.Width(buttonWidth));
            EditorGUILayout.EndHorizontal();
            return clicked;
        }
    }
}
