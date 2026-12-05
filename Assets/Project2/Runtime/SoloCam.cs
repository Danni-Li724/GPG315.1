using System;
using UnityEngine;

namespace SoloCamera
{
    /// <summary>
    /// the one-liners game code calls, like SoloCam.SwitchTo(bossState), SoloCam.Shake(hitShake), SoloCam.ZoomTo(0.8f) or SoloCam.SetPerspective(true).
    /// it just forwards to whichever brain is in the scene, so nothing in the game ever needs a reference to the camera.
    /// </summary>
    public static class SoloCam
    {
        static SoloCamBrain brain;
        static bool warnedNoBrain;

        public static SoloCamBrain Brain => brain;

        // fires whenever a different state takes over, handy for music changes, ui or analytics
        public static event Action<SoloCamState> LiveStateChanged;

        public static void SwitchTo(SoloCamState state, CamBlend? blend = null)
        {
            if (HasBrain())
                brain.SwitchTo(state, blend);
        }

        public static void Release(SoloCamState state, CamBlend? blend = null)
        {
            if (HasBrain())
                brain.Release(state, blend);
        }

        public static void ReturnToPrevious(CamBlend? blend = null)
        {
            if (HasBrain())
                brain.ReturnToPrevious(blend);
        }

        public static void Shake(ShakePreset preset)
        {
            if (HasBrain())
                brain.Shake(preset);
        }

        public static void Shake(float strength, float duration = 0.3f)
        {
            if (HasBrain())
                brain.Shake(strength, duration);
        }

        public static void StopShakes()
        {
            if (HasBrain())
                brain.StopShakes();
        }

        public static void ZoomTo(float multiplier, float duration = 0.5f, Ease ease = Ease.EaseInOut)
        {
            if (HasBrain())
                brain.ZoomTo(multiplier, duration, ease);
        }

        public static void ResetZoom(float duration = 0.5f)
        {
            if (HasBrain())
                brain.ResetZoom(duration);
        }

        public static void SetPerspective(bool perspective, float duration = 0.5f)
        {
            if (HasBrain())
                brain.SetPerspective(perspective, duration);
        }

        public static void ToggleProjection(float duration = 0.5f)
        {
            if (HasBrain())
                brain.ToggleProjection(duration);
        }

        public static void ClearPerspectiveOverride(float duration = 0.5f)
        {
            if (HasBrain())
                brain.ClearPerspectiveOverride(duration);
        }

        internal static void SetBrain(SoloCamBrain newBrain)
        {
            if (brain != null && brain != newBrain)
                Debug.LogWarning($"solocam: more than one SoloCam Brain ({brain.name} and {newBrain.name}), using {newBrain.name}");

            brain = newBrain;
        }

        internal static void ClearBrain(SoloCamBrain oldBrain)
        {
            if (brain == oldBrain)
                brain = null;
        }

        internal static void RaiseLiveStateChanged(SoloCamState state)
        {
            LiveStateChanged?.Invoke(state);
        }

        static bool HasBrain()
        {
            if (brain != null)
                return true;

            if (!warnedNoBrain)
            {
                Debug.LogWarning("solocam: no SoloCam Brain in the scene, open Tools > SoloCam > Setup Window and press Set Up Main Camera");
                warnedNoBrain = true;
            }

            return false;
        }

        // static fields survive between play sessions when domain reload is turned off, so they get wiped at the start of every play
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            brain = null;
            warnedNoBrain = false;
            LiveStateChanged = null;
        }
    }
}