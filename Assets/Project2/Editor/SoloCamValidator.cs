using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SoloCamera
{
    public enum IssueSeverity
    {
        Ok,
        Warning,
        Error
    }

    /// <summary>
    /// one row in the scene check: what's wrong, how bad it is, and optionally a button that fixes it.
    /// </summary>
    public class SoloCamIssue
    {
        public IssueSeverity severity;
        public string message;
        public string fixLabel;
        public Action fix;

        public SoloCamIssue(IssueSeverity severity, string message, string fixLabel = null, Action fix = null)
        {
            this.severity = severity;
            this.message = message;
            this.fixLabel = fixLabel;
            this.fix = fix;
        }
    }

    /// <summary>
    /// looks through the open scene for the usual setup mistakes and returns a list for the setup window's scene check.
    /// it never changes anything by itself, changes only happen when a fix button is pressed, and those go through undo.
    /// </summary>
    public static class SoloCamValidator
    {
        public static List<SoloCamIssue> Run()
        {
            var issues = new List<SoloCamIssue>();

            CheckBrain(issues);
            CheckStates(issues);
            CheckZones(issues);
            CheckPlayer(issues);

            issues.Sort((a, b) => b.severity.CompareTo(a.severity));
            return issues;
        }

        static void CheckBrain(List<SoloCamIssue> issues)
        {
            var brains = Object.FindObjectsByType<SoloCamBrain>(FindObjectsSortMode.None);

            if (brains.Length == 0)
            {
                issues.Add(new SoloCamIssue(IssueSeverity.Error, "no SoloCam Brain in the scene", "Set Up", () => SoloCamSetupService.SetUpMainCamera()));
                return;
            }

            if (brains.Length > 1)
            {
                issues.Add(new SoloCamIssue(IssueSeverity.Warning, "more than one SoloCam Brain, only one will be used", "Select", () => Selection.objects = Array.ConvertAll(brains, b => (Object)b.gameObject)));
                return;
            }

            var brain = brains[0];

            if (brain.StartState == null)
                issues.Add(new SoloCamIssue(IssueSeverity.Error, $"{brain.name}'s brain has no start state", "Set Up", () => SoloCamSetupService.SetUpMainCamera()));
            else
                issues.Add(new SoloCamIssue(IssueSeverity.Ok, $"SoloCam Brain on {brain.name}, starting on {brain.StartState.name}"));

            if (brain.PixelSnapEnabled && brain.GetComponent("PixelPerfectCamera") != null)
            {
                issues.Add(new SoloCamIssue(IssueSeverity.Warning, "pixel snap and a Pixel Perfect Camera are both on, that can jitter", "Turn Off", () =>
                {
                    Undo.RecordObject(brain, "Turn Off Pixel Snap");
                    brain.PixelSnapEnabled = false;
                }));
            }
        }

        static void CheckStates(List<SoloCamIssue> issues)
        {
            foreach (var state in Object.FindObjectsByType<SoloCamState>(FindObjectsSortMode.None))
            {
                if (state.Behaviour == null)
                {
                    issues.Add(new SoloCamIssue(IssueSeverity.Error, $"{state.name} has no behaviour preset", "Add", () =>
                    {
                        Undo.RecordObject(state, "Add Preset");
                        state.Behaviour = SoloCamSetupService.FindOrCreatePreset(typeof(SideScrollBehaviour));
                    }));

                    continue;
                }

                if (state.Behaviour is RoomSnapBehaviour && state.GetComponentInChildren<CamRoomGroup>() == null)
                {
                    issues.Add(new SoloCamIssue(IssueSeverity.Warning, $"{state.name} uses room snap but has no room group", "Add Rooms", () => SoloCamSetupService.CreateRoomGroupFor(state)));
                }

                if (state.Behaviour.NeedsTarget && state.Target == null)
                {
                    var player = SoloCamSetupService.FindPlayer();

                    if (player != null)
                    {
                        issues.Add(new SoloCamIssue(IssueSeverity.Warning, $"{state.name} has no target", "Use Player", () =>
                        {
                            Undo.RecordObject(state, "Set Target");
                            state.Target = player;
                        }));
                    }
                    else
                    {
                        issues.Add(new SoloCamIssue(IssueSeverity.Warning, $"{state.name} has no target", "Select", () => Selection.activeObject = state.gameObject));
                    }
                }
            }
        }

        static void CheckZones(List<SoloCamIssue> issues)
        {
            foreach (var zone in Object.FindObjectsByType<CamZone>(FindObjectsSortMode.None))
            {
                var collider = zone.GetComponent<Collider2D>();

                if (collider != null && !collider.isTrigger)
                {
                    issues.Add(new SoloCamIssue(IssueSeverity.Error, $"{zone.name}'s collider isn't a trigger", "Fix", () =>
                    {
                        Undo.RecordObject(collider, "Make Trigger");
                        collider.isTrigger = true;
                    }));
                }

                if (zone.TargetState == null)
                    issues.Add(new SoloCamIssue(IssueSeverity.Error, $"{zone.name} has no target state", "Select", () => Selection.activeObject = zone.gameObject));
            }
        }

        // a camera following an un-interpolated rigidbody jitters, it's the most common "my camera stutters" cause
        static void CheckPlayer(List<SoloCamIssue> issues)
        {
            var player = GameObject.FindWithTag("Player");

            if (player == null)
            {
                issues.Add(new SoloCamIssue(IssueSeverity.Warning, "nothing is tagged Player, zones and Find Player look for that tag"));
                return;
            }

            var body = player.GetComponent<Rigidbody2D>();

            if (body != null && body.interpolation == RigidbodyInterpolation2D.None)
            {
                issues.Add(new SoloCamIssue(IssueSeverity.Warning, "player's Rigidbody2D interpolation is off, the camera may jitter", "Fix", () =>
                {
                    Undo.RecordObject(body, "Interpolate");
                    body.interpolation = RigidbodyInterpolation2D.Interpolate;
                }));
            }
        }
    }
}
