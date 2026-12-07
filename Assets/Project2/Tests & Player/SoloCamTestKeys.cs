using SoloCamera;
using UnityEngine;
using UnityEngine.InputSystem;

public class SoloCamTestKeys : MonoBehaviour
{
    [SerializeField] SoloCamState altState;
    [SerializeField] ShakePreset shakePreset;
    [SerializeField, Min(0f)] float quickShakeStrength = 0.4f;
    [SerializeField, Range(0.2f, 2f)] float zoomAmount = 0.6f;

    public bool HasAltState => altState != null;
    public bool HasShakePreset => shakePreset != null;

    void Update()
    {
        var keyboard = Keyboard.current;
        if (keyboard == null) return;

        if (keyboard.digit1Key.wasPressedThisFrame) QuickShake();
        if (keyboard.digit2Key.wasPressedThisFrame) PresetShake();
        if (keyboard.digit3Key.wasPressedThisFrame) ZoomIn();
        if (keyboard.digit4Key.wasPressedThisFrame) ResetZoom();
        if (keyboard.digit5Key.wasPressedThisFrame) ToggleProjection();
        if (keyboard.digit6Key.wasPressedThisFrame) SwitchToAlt();
        if (keyboard.digit7Key.wasPressedThisFrame) ReturnToPrevious();
        if (keyboard.digit0Key.wasPressedThisFrame) StopShakes();
    }

    public void QuickShake()
    {
        SoloCam.Shake(quickShakeStrength);
    }

    public void PresetShake()
    {
        if (shakePreset != null) SoloCam.Shake(shakePreset);
    }

    public void ZoomIn()
    {
        SoloCam.ZoomTo(zoomAmount);
    }

    public void ResetZoom()
    {
        SoloCam.ResetZoom();
    }

    public void ToggleProjection()
    {
        SoloCam.ToggleProjection();
    }

    public void SwitchToAlt()
    {
        if (altState != null) SoloCam.SwitchTo(altState);
    }

    public void ReturnToPrevious()
    {
        SoloCam.ReturnToPrevious();
    }

    public void StopShakes()
    {
        SoloCam.StopShakes();
    }
}