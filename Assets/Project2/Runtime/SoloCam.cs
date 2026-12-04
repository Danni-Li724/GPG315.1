using System;
using UnityEngine;

namespace SoloCamera
{
    /// <summary>
    /// the one-liners game code calls, like SoloCam.SwitchTo(bossState), SoloCam.Shake(hitShake) or SoloCam.ZoomTo(0.8f).
    /// it just forwards to whichever brain is in the scene, so nothing in the game ever needs a reference to the camera.
    /// </summary>
    public static class SoloCam
    {
        static SoloCamBrain brain;
        static bool warnedNoBrain;

        public static SoloCamBrain Brain => brain;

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
            // - check there's a brain
            // - forward to brain.ReturnToPrevious
        }

        public static void Shake(ShakePreset preset)
        {
            // - check there's a brain
            // - forward the preset to brain.Shake
        }

        public static void Shake(float strength, float duration = 0.3f)
        {
            // - same as above but the quick strength/duration version
        }

        public static void StopShakes()
        {
            // - forward to brain.StopShakes
        }

        public static void ZoomTo(float multiplier, float duration = 0.5f, Ease ease = Ease.EaseInOut)
        {
            // - check there's a brain
            // - forward multiplier, duration and ease to brain.ZoomTo
        }

        public static void ResetZoom(float duration = 0.5f)
        {
            // - forward to brain.ResetZoom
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
            // - invoke LiveStateChanged if anything is listening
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

        // - add [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] above this
        static void ResetStatics()
        {
            // - clear brain
            // - reset warnedNoBrain
            // - null out LiveStateChanged
        }
    }
}