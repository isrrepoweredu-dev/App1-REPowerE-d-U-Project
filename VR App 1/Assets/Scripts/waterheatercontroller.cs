using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;
using UnityEngine.UI;

public class waterheatercontroller : MonoBehaviour
{
    [Header("Rotation Settings")]
    public Transform rotationParent;        // The object that rotates (Y-axis only)
    public float rotationSensitivity = 1.5f;
    public XRNode controllerNode = XRNode.RightHand;

    private bool isGripping = false;
    private Quaternion lastControllerRotation;
    private bool hasLastRotation = false;
    private bool isLocked = false; // 🚧 Block rotation on confirm

    [Header("Orientation Rating")]
    public Transform southTransform; // Reference direction for South
    public Image[] orientationStars; // Assign 3 UI star images
    public GameObject starPanel;     // Panel containing stars (hidden at start)
    public Button confirmButton;     // Button to confirm orientation

    private void Start()
    {
        // Prevent stars from showing right away
        if (starPanel != null)
            starPanel.SetActive(false);

        // Attach the button event
        if (confirmButton != null)
            confirmButton.onClick.AddListener(ConfirmOrientation);
    }

    private void Update()
    {
        if (isLocked) return; // 🚧 Stop movement if locked

        // If no object assigned, rotate this object
        if (rotationParent == null) rotationParent = transform;

        InputDevice controller = InputDevices.GetDeviceAtXRNode(controllerNode);
        if (!controller.isValid) return;

        // Hold grip to rotate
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
    }

    // When user confirms the rotation
    public void ConfirmOrientation()
    {
        isLocked = true; // Stop rotation

        if (starPanel != null)
            starPanel.SetActive(true);

        ShowOrientationStars();
    }

    void ShowOrientationStars()
    {
        float angleToSouth = Vector3.Angle(rotationParent.forward, southTransform.forward);
        int stars = angleToSouth < 30f ? 3 :
                    angleToSouth < 60f ? 2 :
                    angleToSouth < 120f ? 1 : 0;

        ApplyStarDisplay(orientationStars, stars);
    }

    void ApplyStarDisplay(Image[] starsArray, int starsOn)
    {
        for (int i = 0; i < starsArray.Length; i++)
        {
            Color color = starsArray[i].color;
            color.a = (i < starsOn) ? 1f : 0.2f; // Full opacity if active
            starsArray[i].color = color;
        }
    }

    public void RestartInstallation()
    {
        // Unlock rotation
        isLocked = false;

        // Reset controller rotation tracking
        hasLastRotation = false;

        // Reset grip state
        isGripping = false;

        // Hide stars panel
        if (starPanel != null)
            starPanel.SetActive(false);

        // Reset stars
        ResetStars(orientationStars);
    }

    void ResetStars(Image[] starsArray)
    {
        if (starsArray == null) return;

        foreach (Image star in starsArray)
        {
            Color color = star.color;
            color.a = 0.2f;
            star.color = color;
        }
    }


#if UNITY_EDITOR
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawLine(transform.position, transform.position + transform.up * 0.3f);
    }
#endif
}


