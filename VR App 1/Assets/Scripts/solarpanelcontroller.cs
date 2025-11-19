using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;

public class solarpanelcontroller : MonoBehaviour
{
    [Header("References")]
    public Transform tiltParent;        // 🔁 X-axis tilt (SolarPV_Parent)
    public Transform rotationParent;    // 🔁 Y-axis rotation (SolarPV_Grandparent)

    [Header("Tilt Settings")]
    public float tiltStep = 2f;
    public float tiltMin = -30f;
    public float tiltMax = 0f;

    [Header("Rotation Settings")]
    public float rotationSensitivity = 1.5f;
    public XRNode controllerNode = XRNode.RightHand;

    private bool prevPrimaryButton = false;
    private bool prevSecondaryButton = false;
    private bool isGripping = false;

    private Quaternion lastControllerRotation;
    private bool hasLastRotation = false;

    void Update()
    {
        if (tiltParent == null || rotationParent == null)
        {
            Debug.LogWarning("Please assign both tiltParent and rotationParent.");
            return;
        }

        InputDevice controller = InputDevices.GetDeviceAtXRNode(controllerNode);
        if (!controller.isValid) return;

        // 🔒 Only rotate Y if grip is held
        isGripping = controller.TryGetFeatureValue(CommonUsages.gripButton, out bool gripPressed) && gripPressed;

        if (isGripping)
        {
            if (controller.TryGetFeatureValue(CommonUsages.deviceRotation, out Quaternion currentRot))
            {
                if (hasLastRotation)
                {
                    Quaternion delta = currentRot * Quaternion.Inverse(lastControllerRotation);
                    float deltaYaw = delta.eulerAngles.y;
                    if (deltaYaw > 180f) deltaYaw -= 360f;

                    // ✅ Apply Y rotation to the rotationParent (grandparent)
                    rotationParent.Rotate(0f, deltaYaw * rotationSensitivity, 0f);
                }

                lastControllerRotation = currentRot;
                hasLastRotation = true;
            }
        }
        else
        {
            hasLastRotation = false;
        }

        // 🎮 Button inputs for tilt
        bool primaryButton = controller.TryGetFeatureValue(CommonUsages.primaryButton, out bool pVal) && pVal;
        bool secondaryButton = controller.TryGetFeatureValue(CommonUsages.secondaryButton, out bool sVal) && sVal;

        if (primaryButton && !prevPrimaryButton)
        {
            AdjustTilt(-tiltStep);
        }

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
