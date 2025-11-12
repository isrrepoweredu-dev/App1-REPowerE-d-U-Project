using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;

public class solarpanelcontroller : MonoBehaviour
{
    [Header("References")]
    public Transform tiltParent; // The parent that tilts on X

    [Header("Tilt Settings")]
    public float tiltStep = 2f;       // Degrees per button press
    public float tiltMin = -30f;      // Max downward tilt
    public float tiltMax = 0f;        // Max upward tilt

    [Header("Rotation Settings")]
    public float rotationSensitivity = 1.5f; // Sensitivity multiplier for waving
    public XRNode controllerNode = XRNode.RightHand;

    private bool prevPrimaryButton = false;   // A / X
    private bool prevSecondaryButton = false; // B / Y
    private bool isGripping = false;

    private Quaternion lastControllerRotation;
    private bool hasLastRotation = false;

    void Update()
    {
        if (tiltParent == null)
        {
            Debug.LogWarning("tiltParent not assigned!");
            return;
        }

        InputDevice controller = InputDevices.GetDeviceAtXRNode(controllerNode);
        if (!controller.isValid) return;

        // Check if grip is held
        isGripping = controller.TryGetFeatureValue(CommonUsages.gripButton, out bool gripPressed) && gripPressed;

        // Only allow waving to rotate if grip is held
        if (isGripping)
        {
            if (controller.TryGetFeatureValue(CommonUsages.deviceRotation, out Quaternion currentRot))
            {
                if (hasLastRotation)
                {
                    Quaternion delta = currentRot * Quaternion.Inverse(lastControllerRotation);
                    float deltaYaw = delta.eulerAngles.z;

                    // Normalize angle to [-180, 180]
                    if (deltaYaw > 180f) deltaYaw -= 360f;

                    // Apply to Z-axis of the panel (local)
                    transform.Rotate(0f, 0f, deltaYaw * rotationSensitivity);
                }

                lastControllerRotation = currentRot;
                hasLastRotation = true;
            }
        }
        else
        {
            hasLastRotation = false; // Reset rotation tracking when grip released
        }

        // Button input
        bool primaryButton = controller.TryGetFeatureValue(CommonUsages.primaryButton, out bool pVal) && pVal;
        bool secondaryButton = controller.TryGetFeatureValue(CommonUsages.secondaryButton, out bool sVal) && sVal;

        // A / X → Lower angle (more negative X)
        if (primaryButton && !prevPrimaryButton)
        {
            AdjustTilt(-tiltStep);
        }

        // B / Y → Raise angle (closer to 0)
        if (secondaryButton && !prevSecondaryButton)
        {
            AdjustTilt(tiltStep);
        }

        prevPrimaryButton = primaryButton;
        prevSecondaryButton = secondaryButton;
    }

    void AdjustTilt(float delta)
    {
        Vector3 currentEuler = tiltParent.localEulerAngles;

        float currentX = NormalizeAngle(currentEuler.x);
        float newX = Mathf.Clamp(currentX + delta, tiltMin, tiltMax);

        tiltParent.localRotation = Quaternion.Euler(newX, currentEuler.y, currentEuler.z);
        Debug.Log($"Tilt adjusted to X = {newX}°");
    }

    float NormalizeAngle(float angle)
    {
        if (angle > 180f) angle -= 360f;
        return angle;
    }

#if UNITY_EDITOR
    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawLine(transform.position, transform.position + transform.up * 0.3f);
    }
#endif
}
