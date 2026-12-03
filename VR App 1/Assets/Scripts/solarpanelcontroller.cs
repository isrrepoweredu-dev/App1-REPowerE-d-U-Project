
using UnityEngine;
using UnityEngine.XR;
using UnityEngine.UI;

public class solarpanelcontroller : MonoBehaviour
{
    private enum InstallationState
    {
        Ready,
        Installing,
        Completed
    }

    private InstallationState state = InstallationState.Ready;

    [Header("Panel References")]
    public Transform tiltParent;
    public Transform rotationParent;
    public Transform southTransform;

    [Header("Panel Visuals")]
    public GameObject[] highlightedPanels;
    public GameObject[] normalPanels;

    [Header("Tilt Settings")]
    public float[] allowedTilts = { 0f, -10f, -20f, -30f };
    private int tiltIndex = 0;

    [Header("Rotation Settings")]
    public float rotationSensitivity = 1.5f;
    public XRNode controllerNode = XRNode.RightHand;

    private Quaternion initialRotation;
    private Quaternion initialTiltRotation;

    private bool previousPrimary;
    private bool previousSecondary;
    private bool hasLastRotation;
    private Quaternion lastControllerRotation;

    [Header("UI Feedback")]
    public Image upArrowImage;
    public Image downArrowImage;
    public Text angleDisplayText;
    public float inactiveAlpha = 0.4f;

    [Header("Scoring UI")]
    public Image[] orientationStars;
    public Image[] tiltStars;
    public GameObject starPanel;

    void Start()
    {
        if (rotationParent == null || tiltParent == null)
        {
            Debug.LogError("Solar panel transforms are missing!");
            enabled = false;
            return;
        }

        initialRotation = rotationParent.localRotation;
        initialTiltRotation = tiltParent.localRotation;

        ResetInstallation();
    }

    void Update()
    {
        if (state != InstallationState.Installing)
            return;

        InputDevice controller =
            InputDevices.GetDeviceAtXRNode(controllerNode);

        if (!controller.isValid)
        {
            hasLastRotation = false;
            previousPrimary = false;
            previousSecondary = false;
            return;
        }

        HandleRotation(controller);
        HandleTilt(controller);
    }

    // STAGE 1: Start the installation
    public void StartInstallation()
    {
        if (state != InstallationState.Ready)
            return;

        state = InstallationState.Installing;

        SetPanelVisuals(false);

        ResetControllerInputs();

        Debug.Log("Solar installation started.");
    }

    // Rotate using the right controller grip
    void HandleRotation(InputDevice controller)
    {
        bool gripping =
            controller.TryGetFeatureValue(
                CommonUsages.gripButton,
                out bool gripPressed) && gripPressed;

        if (gripping)
        {
            if (controller.TryGetFeatureValue(
                CommonUsages.deviceRotation,
                out Quaternion currentRotation))
            {
                if (hasLastRotation)
                {
                    Quaternion delta =
                        currentRotation *
                        Quaternion.Inverse(lastControllerRotation);

                    float yaw = Mathf.DeltaAngle(
                        0f, delta.eulerAngles.y);

                    rotationParent.Rotate(
                        0f,
                        yaw * rotationSensitivity,
                        0f,
                        Space.Self);
                }

                lastControllerRotation = currentRotation;
                hasLastRotation = true;
            }
            else
            {
                hasLastRotation = false;
            }
        }
        else
        {
            hasLastRotation = false;
        }
    }

    // Change tilt using X/Y or A/B
    void HandleTilt(InputDevice controller)
    {
        bool primary =
            controller.TryGetFeatureValue(
                CommonUsages.primaryButton,
                out bool primaryPressed) && primaryPressed;

        bool secondary =
            controller.TryGetFeatureValue(
                CommonUsages.secondaryButton,
                out bool secondaryPressed) && secondaryPressed;

        if (primary && !previousPrimary)
            ChangeTilt(+1);

        if (secondary && !previousSecondary)
            ChangeTilt(-1);

        UpdateUIFeedback(
            primary ? 1 : (secondary ? -1 : 0));

        previousPrimary = primary;
        previousSecondary = secondary;
    }

    void ChangeTilt(int direction)
    {
        if (allowedTilts == null || allowedTilts.Length == 0)
            return;

        tiltIndex = Mathf.Clamp(
            tiltIndex + direction,
            0,
            allowedTilts.Length - 1);

        ApplyTilt();

        Debug.Log("Tilt index: " + tiltIndex);
    }

    void ApplyTilt()
    {
        if (allowedTilts == null || allowedTilts.Length == 0)
            return;

        float tilt = allowedTilts[tiltIndex];

        Vector3 initialEuler = initialTiltRotation.eulerAngles;

        tiltParent.localRotation = Quaternion.Euler(
            tilt,
            initialEuler.y,
            initialEuler.z);

        if (angleDisplayText != null)
        {
            float displayedAngle = 30f + tilt;

            angleDisplayText.text =
                displayedAngle.ToString("0") + "°";
        }
    }

    // STAGE 2: Confirm installation
    public void ConfirmInstallation()
    {
        if (state != InstallationState.Installing)
            return;

        state = InstallationState.Completed;

        ResetControllerInputs();

        CalculateOrientationScore();
        CalculateTiltScore();

        if (starPanel != null)
            starPanel.SetActive(true);

        Debug.Log("Solar installation confirmed.");
    }

    void CalculateOrientationScore()
    {
        if (southTransform == null)
        {
            Debug.LogWarning("South Transform not assigned!");
            SetStars(orientationStars, 0);
            return;
        }

        Vector3 panelDirection =
            Vector3.ProjectOnPlane(
                rotationParent.forward, Vector3.up);

        Vector3 southDirection =
            Vector3.ProjectOnPlane(
                southTransform.forward, Vector3.up);

        if (panelDirection.sqrMagnitude < 0.0001f ||
            southDirection.sqrMagnitude < 0.0001f)
        {
            SetStars(orientationStars, 0);
            return;
        }

        float angle = Vector3.Angle(
            panelDirection,
            southDirection);

        int score;

        if (angle < 30f)
            score = 3;
        else if (angle < 60f)
            score = 2;
        else if (angle < 120f)
            score = 1;
        else
            score = 0;

        SetStars(orientationStars, score);

        Debug.Log("Orientation score: " + score);
    }

    void CalculateTiltScore()
    {
        // Score comes from the CURRENT tilt index.
        int score = Mathf.Clamp(3 - tiltIndex, 0, 3);

        SetStars(tiltStars, score);

        Debug.Log(
            "Tilt index: " + tiltIndex +
            " | Tilt score: " + score);
    }

    void SetStars(Image[] stars, int score)
    {
        if (stars == null)
            return;

        for (int i = 0; i < stars.Length; i++)
        {
            if (stars[i] == null)
                continue;

            Color color = stars[i].color;
            color.a = i < score ? 1f : 0.2f;
            stars[i].color = color;
        }
    }

    // STAGE 3: Restart the complete process
    public void RestartInstallation()
    {
        ResetInstallation();

        Debug.Log("Solar installation restarted.");
    }

    void ResetInstallation()
    {
        state = InstallationState.Ready;

        ResetControllerInputs();

        // Restore the initial orientation
        rotationParent.localRotation = initialRotation;

        // Restore the initial tilt
        tiltIndex = 0;
        tiltParent.localRotation = initialTiltRotation;
        ApplyTilt();

        // Reset both scores
        SetStars(orientationStars, 0);
        SetStars(tiltStars, 0);

        if (starPanel != null)
            starPanel.SetActive(false);

        // Restore highlighted panels
        SetPanelVisuals(true);

        UpdateUIFeedback(0);
    }

    void SetPanelVisuals(bool showHighlighted)
    {
        if (highlightedPanels != null)
        {
            foreach (GameObject panel in highlightedPanels)
            {
                if (panel != null)
                    panel.SetActive(showHighlighted);
            }
        }

        if (normalPanels != null)
        {
            foreach (GameObject panel in normalPanels)
            {
                if (panel != null)
                    panel.SetActive(!showHighlighted);
            }
        }
    }

    void ResetControllerInputs()
    {
        previousPrimary = false;
        previousSecondary = false;
        hasLastRotation = false;
    }

    void UpdateUIFeedback(int direction)
    {
        if (upArrowImage != null)
        {
            Color color = upArrowImage.color;
            color.a = direction > 0 ? 1f : inactiveAlpha;
            upArrowImage.color = color;
        }

        if (downArrowImage != null)
        {
            Color color = downArrowImage.color;
            color.a = direction < 0 ? 1f : inactiveAlpha;
            downArrowImage.color = color;
        }
    }
}
