using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;

public class solarpanelcontroller : MonoBehaviour
{
    // Actual X-axis values that match visual tilt
    public float[] tiltAngles = { -120.742f, -110.064f, -90f, -81.103f };
    private int tiltIndex = 0;

    public float rotationStep = 15f;

    private bool prevRightPrimary = false;
    private bool prevRightSecondary = false;

    void Update()
    {
        var rightHand = InputDevices.GetDeviceAtXRNode(XRNode.RightHand);
        if (!rightHand.isValid) return;

        // A / X = tilt
        bool rightPrimary = rightHand.TryGetFeatureValue(CommonUsages.primaryButton, out bool primaryValue) && primaryValue;
        if (rightPrimary && !prevRightPrimary)
        {
            CycleTiltAngle();
        }
        prevRightPrimary = rightPrimary;

        // B / Y = rotate Z
        bool rightSecondary = rightHand.TryGetFeatureValue(CommonUsages.secondaryButton, out bool secondaryValue) && secondaryValue;
        if (rightSecondary && !prevRightSecondary)
        {
            RotatePanel();
        }
        prevRightSecondary = rightSecondary;
    }

    void CycleTiltAngle()
    {
        tiltIndex = (tiltIndex + 1) % tiltAngles.Length;
        float tiltX = tiltAngles[tiltIndex];

        Vector3 currentEuler = transform.localEulerAngles;
        transform.localRotation = Quaternion.Euler(tiltX, 0f, currentEuler.z);

        Debug.Log($"Tilt set to: {tiltX}° (real-world value), Z stays at {currentEuler.z}°");
    }

    void RotatePanel()
    {
        Vector3 currentEuler = transform.localEulerAngles;
        float newZ = currentEuler.z + rotationStep;
        transform.localRotation = Quaternion.Euler(currentEuler.x, 0f, newZ);

        Debug.Log($"Rotated panel Z to: {newZ}°");
    }

#if UNITY_EDITOR
    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, 0.25f);
    }
#endif
}
