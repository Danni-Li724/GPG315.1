using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace SoloCamera
{
    /// <summary>
    /// an on-screen readout for testing: live state, stack, blend progress, zoom, shakes, projection and fps.
    /// it only reads from the brain and never changes anything.
    /// </summary>
    public class SoloCamDebugHUD : MonoBehaviour
    {
        public enum Corner
        {
            TopLeft,
            TopRight,
            BottomLeft,
            BottomRight
        }

        [SerializeField] bool visible = true;
        [SerializeField] Corner corner = Corner.TopLeft;
        [SerializeField] bool showInBuilds;
        [SerializeField] float width = 340f;

        readonly List<string> lines = new List<string>();
        float smoothedFps;
        GUIStyle labelStyle;

        public void Toggle()
        {
            visible = !visible;
        }

        void Awake()
        {
            if (!Application.isEditor && !showInBuilds)
                enabled = false;
        }

        void Update()
        {
            var fps = Time.unscaledDeltaTime > 0f ? 1f / Time.unscaledDeltaTime : 0f;
            smoothedFps = Mathf.Lerp(smoothedFps, fps, 0.1f);
        }

        void OnGUI()
        {
            if (!visible)
                return;

            BuildLines();

            labelStyle ??= new GUIStyle(GUI.skin.label) { fontSize = 12, richText = true };

            const float lineHeight = 18f;
            var height = lines.Count * lineHeight + 12f;
            var area = PlaceInCorner(width, height);

            GUI.Box(area, GUIContent.none);

            for (var i = 0; i < lines.Count; i++)
                GUI.Label(new Rect(area.x + 8f, area.y + 6f + i * lineHeight, width - 16f, lineHeight), lines[i], labelStyle);
        }

        void BuildLines()
        {
            lines.Clear();
            lines.Add("<b>solocam debug</b>");

            var brain = SoloCam.Brain;

            if (brain == null)
            {
                lines.Add("brain: <color=#ff8080>none in scene</color>");
            }
            else
            {
                lines.Add($"live: {(brain.Live != null ? brain.Live.name : "none")}");
                lines.Add($"stack: {string.Join(" > ", brain.Stack.Select(s => s != null ? s.name : "(missing)"))}");
                lines.Add($"blend: {brain.BlendProgress * 100f:0}%");
                lines.Add(brain.ZoomBlocked ? "zoom: off (pixel perfect camera)" : $"zoom: x{brain.ZoomMultiplier:0.00}");
                lines.Add($"shakes running: {brain.ShakeCount}");
                lines.Add($"projection: {(brain.IsPerspective ? "perspective" : "orthographic")}{(brain.HasPerspectiveOverride ? " (override)" : "")} · mix {brain.ProjectionMix:0.00}");
            }

            lines.Add($"fps: {smoothedFps:0}");
        }

        Rect PlaceInCorner(float boxWidth, float boxHeight)
        {
            const float margin = 10f;
            var x = corner == Corner.TopLeft || corner == Corner.BottomLeft ? margin : Screen.width - boxWidth - margin;
            var y = corner == Corner.TopLeft || corner == Corner.TopRight ? margin : Screen.height - boxHeight - margin;
            return new Rect(x, y, boxWidth, boxHeight);
        }
    }
}