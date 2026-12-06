using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace SoloCamera
{
    /// <summary>
    /// the setup window, built with UI Toolkit: one click sets up the camera, the other buttons add states, bounds, zones and rooms,
    /// and the scene check lists problems with fix buttons. it's only wiring, the real work is in SoloCamSetupService and SoloCamValidator.
    /// cutscenes stay greyed out until that feature is built.
    /// </summary>
    public class SoloCamSetupWindow : EditorWindow
    {
        [SerializeField] VisualTreeAsset uxml;

        List<SoloCamIssue> issues = new List<SoloCamIssue>();
        DropdownField behaviourDropdown;
        ListView issueList;

        // "Tools/SoloCam" stays a submenu only, an item on that exact path would hide everything under it (the sprite tools bug)
        [MenuItem("Tools/SoloCam/Setup Window", false, 0)]
        public static void Open()
        {
            var window = GetWindow<SoloCamSetupWindow>();
            window.titleContent = new GUIContent("SoloCam Setup");
            window.minSize = new Vector2(360f, 440f);
        }

        public void CreateGUI()
        {
            var root = rootVisualElement;

            if (uxml == null)
            {
                root.Add(new Label("uxml not assigned, drag SoloCamSetupWindow.uxml into this script's slot in the inspector and reopen"));
                return;
            }

            uxml.CloneTree(root);

            behaviourDropdown = root.Q<DropdownField>("BehaviourDropdown");

            if (behaviourDropdown != null)
            {
                behaviourDropdown.choices = new List<string>(SoloCamSetupService.BehaviourNames);
                behaviourDropdown.index = 1;
            }

            Hook(root, "SetupCameraButton", () => SoloCamSetupService.SetUpMainCamera());
            Hook(root, "AddStateButton", () => SoloCamSetupService.CreateState(SelectedBehaviourType()));
            Hook(root, "AddBoundsButton", () => SoloCamSetupService.CreateBounds());
            Hook(root, "AddZoneButton", () => SoloCamSetupService.CreateZone(SelectedState()));
            Hook(root, "AddRoomGroupButton", () => SoloCamSetupService.CreateRoomGroup());
            Hook(root, "AddRoomButton", () => SoloCamSetupService.AddRoomToGroup(SelectedRoomGroup()));
            Hook(root, "CreatePresetsButton", SoloCamSetupService.CreateDefaultPresets);
            Hook(root, "OpenPresetsButton", SoloCamSetupService.PingPresetsFolder);
            Hook(root, "RefreshButton", () => { });

            NotBuiltYet(root, "AddCutsceneButton");

            SetUpIssueList(root);
            RefreshIssues();
        }

        void Hook(VisualElement root, string buttonName, Action onClick)
        {
            var button = root.Q<Button>(buttonName);

            if (button == null)
            {
                Debug.LogWarning($"solocam setup window: no button called {buttonName} in the uxml");
                return;
            }

            button.clicked += () =>
            {
                onClick();
                RefreshIssues();
            };
        }

        static void NotBuiltYet(VisualElement root, string buttonName)
        {
            var button = root.Q<Button>(buttonName);

            if (button == null)
                return;

            button.SetEnabled(false);
            button.tooltip = "coming in a later step";
        }

        Type SelectedBehaviourType()
        {
            var index = behaviourDropdown != null ? Mathf.Max(0, behaviourDropdown.index) : 0;
            return SoloCamSetupService.BehaviourTypes[index];
        }

        static SoloCamState SelectedState()
        {
            var selected = Selection.activeGameObject;
            return selected != null ? selected.GetComponent<SoloCamState>() : null;
        }

        // works whether a room, the group itself, or the room snap state is selected
        static CamRoomGroup SelectedRoomGroup()
        {
            var selected = Selection.activeGameObject;

            if (selected == null)
                return null;

            var group = selected.GetComponentInParent<CamRoomGroup>();

            if (group == null)
                group = selected.GetComponentInChildren<CamRoomGroup>();

            return group;
        }

        void SetUpIssueList(VisualElement root)
        {
            issueList = root.Q<ListView>("IssueList");

            if (issueList == null)
                return;

            issueList.makeItem = MakeIssueRow;
            issueList.bindItem = BindIssueRow;
            issueList.selectionType = SelectionType.None;
        }

        VisualElement MakeIssueRow()
        {
            var row = new VisualElement();
            row.AddToClassList("issue-row");

            var icon = new Label { name = "Icon" };
            icon.AddToClassList("issue-icon");

            var message = new Label { name = "Message" };
            message.AddToClassList("issue-label");

            var fix = new Button { name = "Fix" };
            fix.AddToClassList("issue-fix");

            // reads whichever issue is on the button right now, because rows get recycled as the list scrolls
            fix.clicked += () =>
            {
                (fix.userData as SoloCamIssue)?.fix?.Invoke();
                RefreshIssues();
            };

            row.Add(icon);
            row.Add(message);
            row.Add(fix);
            return row;
        }

        void BindIssueRow(VisualElement row, int index)
        {
            var issue = issues[index];
            var icon = row.Q<Label>("Icon");
            var fix = row.Q<Button>("Fix");

            icon.text = issue.severity switch
            {
                IssueSeverity.Error => "✕",
                IssueSeverity.Warning => "!",
                _ => "✓"
            };

            icon.EnableInClassList("ok", issue.severity == IssueSeverity.Ok);
            icon.EnableInClassList("warning", issue.severity == IssueSeverity.Warning);
            icon.EnableInClassList("error", issue.severity == IssueSeverity.Error);

            row.Q<Label>("Message").text = issue.message;

            fix.style.display = issue.fix != null ? DisplayStyle.Flex : DisplayStyle.None;
            fix.text = issue.fixLabel;
            fix.userData = issue;
        }

        void RefreshIssues()
        {
            if (issueList == null)
                return;

            issues = SoloCamValidator.Run();
            issueList.itemsSource = issues;
            issueList.RefreshItems();
        }

        void OnHierarchyChange()
        {
            RefreshIssues();
        }

        void OnFocus()
        {
            RefreshIssues();
        }
    }
}
