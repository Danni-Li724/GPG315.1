using SoloCamera;
using UnityEngine;
using UnityEngine.InputSystem;

public class SoloCamTestKeys : MonoBehaviour
{
    [SerializeField] SoloCamState altState;
    [SerializeField] ShakePreset shakePreset;

    void Update()
    {
        var keyboard = Keyboard.current;
        if (keyboard == null) return;

        if (keyboard.digit1Key.wasPressedThisFrame) SoloCam.Shake(0.4f);
        if (keyboard.digit2Key.wasPressedThisFrame && shakePreset != null) SoloCam.Shake(shakePreset);
        if (keyboard.digit3Key.wasPressedThisFrame) SoloCam.ZoomTo(0.6f);
        if (keyboard.digit4Key.wasPressedThisFrame) SoloCam.ResetZoom();
        if (keyboard.digit5Key.wasPressedThisFrame) SoloCam.ToggleProjection();
        if (keyboard.digit6Key.wasPressedThisFrame && altState != null) SoloCam.SwitchTo(altState);
        if (keyboard.digit7Key.wasPressedThisFrame) SoloCam.ReturnToPrevious();
        if (keyboard.digit0Key.wasPressedThisFrame) SoloCam.StopShakes();
    }
}
