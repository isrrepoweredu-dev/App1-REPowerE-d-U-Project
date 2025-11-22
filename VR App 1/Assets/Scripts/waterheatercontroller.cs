using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;

public class waterheatercontroller : MonoBehaviour
{
    [Header("Rotation Settings")]
    public Transform rotationParent;        // 🔁 Y-axis rotation target
    public float rotationSensitivity = 1.5f;
    public XRNode controllerNode = XRNode.RightHand;

    private bool isGripping = false;
    private Quaternion lastControllerRotation;
    private bool hasLastRotation = false;

    void Update()
    {
        // If nothing assigned, rotate this object itself
        if (rotationParent == null)
        {
            rotationParent = transform;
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

                    // ✅ Apply Y rotation to the rotationParent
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
    }

#if UNITY_EDITOR
    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawLine(transform.position, transform.position + transform.up * 0.3f);
    }
#endif
}
