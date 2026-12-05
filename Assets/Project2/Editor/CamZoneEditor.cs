using UnityEditor;
using UnityEngine;

namespace SoloCamera
{
    /// <summary>
    /// the zone's inspector: catches the classic mistakes (collider not a trigger, no target state) with fix buttons,
    /// shows the player tag as a proper tag dropdown, and has simulate buttons so a zone can be tested without walking to it.
    /// </summary>
    [CustomEditor(typeof(CamZone))]
    public class CamZoneEditor : Editor
    {
        SerializedProperty targetState;
        SerializedProperty playerTag;
        SerializedProperty overrideBlend;
        SerializedProperty blend;
        SerializedProperty exitMode;
        SerializedProperty onEnter;
        SerializedProperty onExit;

        void OnEnable()
        {
            targetState = serializedObject.FindProperty("targetState");
            playerTag = serializedObject.FindProperty("playerTag");
            overrideBlend = serializedObject.FindProperty("overrideBlend");
            blend = serializedObject.FindProperty("blend");
            exitMode = serializedObject.FindProperty("exitMode");
            onEnter = serializedObject.FindProperty("onEnter");
            onExit = serializedObject.FindProperty("onExit");
        }

        public override void OnInspectorGUI()
        {
            var zone = (CamZone)target;
            var collider = zone.GetComponent<Collider2D>();

            if (collider != null && !collider.isTrigger &&
                SoloCamGUI.HelpWithButton("the collider isn't a trigger, so the player will bump into it instead of walking through", MessageType.Error, "Fix"))
            {
                Undo.RecordObject(collider, "Make Trigger");
                collider.isTrigger = true;
            }

            serializedObject.Update();

            if (SoloCamGUI.Section("Switches To", "Zone.Target"))
            {
                // Create makes a fixed state right where the zone is, the most common thing a zone switches to
                if (SoloCamGUI.PropertyWithButton(targetState, "Create"))
                {
                    var state = SoloCamSetupService.CreateState(typeof(FixedBehaviour), false);
                    state.transform.position = zone.transform.position;
                    targetState.objectReferenceValue = state;
                }

                if (targetState.objectReferenceValue == null)
                    EditorGUILayout.HelpBox("pick the state this zone switches to, or press Create for a fixed shot here", MessageType.Warning);
            }

            if (SoloCamGUI.Section("Trigger", "Zone.Trigger"))
            {
                playerTag.stringValue = EditorGUILayout.TagField("Player Tag", playerTag.stringValue);
                EditorGUILayout.PropertyField(exitMode, new GUIContent("On Exit"));
            }

            if (SoloCamGUI.Section("Blend", "Zone.Blend"))
            {
                EditorGUILayout.PropertyField(overrideBlend, new GUIContent("Override State's Blend"));

                using (new EditorGUI.DisabledScope(!overrideBlend.boolValue))
                {
                    EditorGUILayout.PropertyField(blend.FindPropertyRelative("duration"));
                    EditorGUILayout.PropertyField(blend.FindPropertyRelative("ease"));
                }
            }

            if (SoloCamGUI.Section("Events", "Zone.Events", false))
            {
                EditorGUILayout.PropertyField(onEnter);
                EditorGUILayout.PropertyField(onExit);
            }

            serializedObject.ApplyModifiedProperties();

            if (SoloCamGUI.Section("Live Preview", "Zone.Live"))
            {
                SoloCamGUI.PlayModeOnly(() =>
                {
                    EditorGUILayout.BeginHorizontal();

                    if (GUILayout.Button("Simulate Enter"))
                        SoloCam.SwitchTo(zone.TargetState);

                    if (GUILayout.Button("Simulate Exit"))
                        SoloCam.Release(zone.TargetState);

                    EditorGUILayout.EndHorizontal();
                });
            }
        }
    }
}