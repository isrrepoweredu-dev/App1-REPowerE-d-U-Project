using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;
using UnityEngine.UI;

public class solarpanelcontroller : MonoBehaviour
{
    [Header("References")]
    public Transform tiltParent;        // 🔁 X-axis tilt (SolarPV_Parent)
    public Transform rotationParent;    // 🔁 Y-axis rotation (SolarPV_Grandparent)

    [Header("Tilt Settings")]
    public float[] allowedTilts = new float[] { 0f, -10f, -20f, -30f };
    private int tiltIndex = 0;

    [Header("Rotation Settings")]
    public float rotationSensitivity = 1.5f;
    public XRNode controllerNode = XRNode.RightHand;

    private bool prevPrimaryButton = false;
    private bool prevSecondaryButton = false;
    private bool isGripping = false;

    private Quaternion lastControllerRotation;
    private bool hasLastRotation = false;

    [Header("UI Feedback")]
    public Image upArrowImage;
    public Image downArrowImage;
    public Text angleDisplayText; // Use TMP_Text if using TextMeshPro
    public float inactiveAlpha = 0.4f;

    void Start()
    {
        if (tiltParent != null && allowedTilts.Length > 0)
        {
            float currentX = NormalizeAngle(tiltParent.localEulerAngles.x);
            int closestIdx = 0;
            float closestDiff = Mathf.Abs(currentX - allowedTilts[closestIdx]);

            for (int i = 1; i < allowedTilts.Length; i++)
            {
                float diff = Mathf.Abs(currentX - allowedTilts[i]);
                if (diff < closestDiff)
                {
                    closestDiff = diff;
                    closestIdx = i;
                }
            }

            tiltIndex = closestIdx;
            ApplyTilt();
            UpdateUIFeedback(0); // Update UI with starting value
        }
    }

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

        // 🔼🔽 Tilt button inputs
        bool primaryButton = controller.TryGetFeatureValue(CommonUsages.primaryButton, out bool pVal) && pVal;
        bool secondaryButton = controller.TryGetFeatureValue(CommonUsages.secondaryButton, out bool sVal) && sVal;

        if (primaryButton && !prevPrimaryButton)
        {
            ChangeTilt(+1);
        }
        if (secondaryButton && !prevSecondaryButton)
        {
            ChangeTilt(-1);
        }

        // 🖼 UI feedback based on button press
        UpdateUIFeedback(primaryButton ? 1 : (secondaryButton ? -1 : 0));

        prevPrimaryButton = primaryButton;
        prevSecondaryButton = secondaryButton;
    }

    void ChangeTilt(int direction)
    {
        tiltIndex = Mathf.Clamp(tiltIndex + direction, 0, allowedTilts.Length - 1);
        ApplyTilt();
    }

    void ApplyTilt()
    {
        Vector3 currentEuler = tiltParent.localEulerAngles;
        float targetX = allowedTilts[tiltIndex];
        tiltParent.localRotation = Quaternion.Euler(targetX, currentEuler.y, currentEuler.z);
        Debug.Log($"Tilt set to X = {targetX}°");

        // Update UI
        if (angleDisplayText != null)
            if(targetX == -30f)
            {
                angleDisplayText.text = $"0º";
            }
            else if (targetX == -20f)
            {
                angleDisplayText.text = $"10º";
            }
            else if (targetX == -10f)
            {
                angleDisplayText.text = $"20º";
            }
            else if (targetX == 0f)
            {
                angleDisplayText.text = $"30º";
            }

    }

    void UpdateUIFeedback(int direction)
    {
        if (upArrowImage == null || downArrowImage == null) return;

        Color up = upArrowImage.color;
        Color down = downArrowImage.color;

        if (direction > 0) // Going up
        {
            up.a = 1f;
            down.a = inactiveAlpha;
        }
        else if (direction < 0) // Going down
        {
            up.a = inactiveAlpha;
            down.a = 1f;
        }
        else // No input
        {
            up.a = 1f;
            down.a = 1f;
        }

        upArrowImage.color = up;
        downArrowImage.color = down;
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