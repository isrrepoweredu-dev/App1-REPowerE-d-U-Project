using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;
using UnityEngine.UI;

public class solarpanelcontroller : MonoBehaviour
{
    [Header("References")]
    public Transform tiltParent;
    public Transform rotationParent;
    public Transform southTransform; // Referência para direção sul

    [Header("Tilt Settings")]
    public float[] allowedTilts = new float[] { 0f, -10f, -20f, -30f };
    private int tiltIndex = 0;

    [Header("Rotation Settings")]
    public float rotationSensitivity = 1.5f;
    public XRNode controllerNode = XRNode.RightHand;

    private bool prevPrimaryButton = false;
    private bool prevSecondaryButton = false;
    private bool isGripping = false;
    private bool isLocked = false; // 🚧 NOVO: bloquear movimento

    private Quaternion lastControllerRotation;
    private bool hasLastRotation = false;

    [Header("UI Feedback")]
    public Image upArrowImage;
    public Image downArrowImage;
    public Text angleDisplayText;
    public float inactiveAlpha = 0.4f;

    [Header("Confirmation UI")]
    public Button concludeButton;
    public Image[] orientationStars; // 3 imagens
    public Image[] tiltStars;        // 3 imagens
    public GameObject starPanel;     // Painel que contém as estrelas

    void Start()
    {
        if (starPanel != null) starPanel.SetActive(false);

        if (concludeButton != null)
            concludeButton.onClick.AddListener(ConfirmInstallation);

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
            UpdateUIFeedback(0);
        }
    }

    void Update()
    {
        if (isLocked) return; // 🚧 Se estiver bloqueado, não pode mover

        if (tiltParent == null || rotationParent == null) return;

        InputDevice controller = InputDevices.GetDeviceAtXRNode(controllerNode);
        if (!controller.isValid) return;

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

        bool primaryButton = controller.TryGetFeatureValue(CommonUsages.primaryButton, out bool pVal) && pVal;
        bool secondaryButton = controller.TryGetFeatureValue(CommonUsages.secondaryButton, out bool sVal) && sVal;

        if (primaryButton && !prevPrimaryButton) ChangeTilt(+1);
        if (secondaryButton && !prevSecondaryButton) ChangeTilt(-1);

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

        if (angleDisplayText != null)
        {
            if (targetX == -30f) angleDisplayText.text = "0º";
            else if (targetX == -20f) angleDisplayText.text = "10º";
            else if (targetX == -10f) angleDisplayText.text = "20º";
            else if (targetX == 0f) angleDisplayText.text = "30º";
        }
    }

    void UpdateUIFeedback(int direction)
    {
        if (upArrowImage == null || downArrowImage == null) return;

        Color up = upArrowImage.color;
        Color down = downArrowImage.color;

        up.a = direction > 0 ? 1f : inactiveAlpha;
        down.a = direction < 0 ? 1f : inactiveAlpha;

        upArrowImage.color = up;
        downArrowImage.color = down;
    }

    public void ConfirmInstallation()
    {
        isLocked = true;
        if (starPanel != null) starPanel.SetActive(true);
        ShowOrientationStars();
        ShowTiltStars();
    }

    void ShowOrientationStars()
    {
        float angleToSouth = Vector3.Angle(rotationParent.forward, southTransform.forward);
        int stars = angleToSouth < 30f ? 3 : (angleToSouth < 60f ? 2 : (angleToSouth < 120f ? 1 : 0));
        ApplyStarDisplay(orientationStars, stars);
    }

    void ShowTiltStars()
    {
        float currentTilt = allowedTilts[tiltIndex];
        int stars = currentTilt == 0f ? 3 : (currentTilt == -10f ? 2 : (currentTilt == -20f ? 1 : 0));
        ApplyStarDisplay(tiltStars, stars);
    }

    void ApplyStarDisplay(Image[] starsArray, int starsOn)
    {
        for (int i = 0; i < starsArray.Length; i++)
        {
            Color color = starsArray[i].color;
            color.a = (i < starsOn) ? 1f : 0.2f;
            starsArray[i].color = color;
        }
    }

    float NormalizeAngle(float angle)
    {
        if (angle > 180f) angle -= 360f;
        return angle;
    }


    public void RestartInstallation()
    {


        isLocked = false;

        // Reset controller states
        prevPrimaryButton = false;
        prevSecondaryButton = false;
        isGripping = false;
        hasLastRotation = false;

        if (starPanel != null)
            starPanel.SetActive(false);

        ResetStars(orientationStars);
        ResetStars(tiltStars);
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
}