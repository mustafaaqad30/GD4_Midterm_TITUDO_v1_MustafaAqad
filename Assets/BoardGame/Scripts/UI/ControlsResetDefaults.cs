
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class ControlsResetDefaults : MonoBehaviour
{
    [Header("Reset Button")]
    [SerializeField] private Button resetDefaultsButton;

    [Header("Mouse Settings")]
    [SerializeField] private Slider mouseSensitivitySlider;
    [SerializeField] private Toggle invertMouseXToggle;
    [SerializeField] private Toggle invertMouseYToggle;

    [Header("Camera Settings")]
    [SerializeField] private Toggle cameraSmoothingToggle;
    [SerializeField] private Slider cameraSmoothingStrengthSlider;

    [Header("Optional Value Texts")]
    [SerializeField] private TMP_Text sensitivityValueText;
    [SerializeField] private TMP_Text strengthValueText;

    private void Start()
    {
        if (resetDefaultsButton != null)
        {
            resetDefaultsButton.onClick.AddListener(
                ResetDefaults);
        }
    }

    public void ResetDefaults()
    {
        // Reset saved settings.

        PlayerPrefs.SetFloat(
            MouseSensitivitySettings.SaveKey,
            MouseSensitivitySettings.DefaultSensitivity);

        PlayerPrefs.SetInt(
            InvertMouseXSettings.SaveKey, 0);

        PlayerPrefs.SetInt(
            InvertMouseYSettings.SaveKey, 0);

        PlayerPrefs.SetInt(
            CameraSmoothingSettings.SaveKey, 1);

        PlayerPrefs.SetFloat(
            CameraSmoothingStrengthSettings.SaveKey,
            CameraSmoothingStrengthSettings.DefaultStrength);

        // Reset Mouse Sensitivity.

        if (mouseSensitivitySlider != null)
        {
            mouseSensitivitySlider.SetValueWithoutNotify(
                MouseSensitivitySettings.DefaultSensitivity);
        }

        // Reset Invert Mouse X.

        if (invertMouseXToggle != null)
        {
            invertMouseXToggle.SetIsOnWithoutNotify(false);
        }

        // Reset Invert Mouse Y.

        if (invertMouseYToggle != null)
        {
            invertMouseYToggle.SetIsOnWithoutNotify(false);
        }

        // Enable Camera Smoothing.

        if (cameraSmoothingToggle != null)
        {
            cameraSmoothingToggle.SetIsOnWithoutNotify(true);
        }

        // Reset Camera Smoothing Strength.

        if (cameraSmoothingStrengthSlider != null)
        {
            cameraSmoothingStrengthSlider
                .SetValueWithoutNotify(
                    CameraSmoothingStrengthSettings
                        .DefaultStrength);

            cameraSmoothingStrengthSlider.interactable = true;
        }

        // Update percentage texts.

        if (sensitivityValueText != null)
        {
            sensitivityValueText.text =
                Mathf.RoundToInt(
                    MouseSensitivitySettings.DefaultSensitivity)
                + "%";
        }

        if (strengthValueText != null)
        {
            strengthValueText.text =
                Mathf.RoundToInt(
                    CameraSmoothingStrengthSettings.DefaultStrength)
                + "%";
        }

        // Save all changes.

        PlayerPrefs.Save();

        Debug.Log(
            "[Controls] All defaults restored successfully.");
    }

    private void OnDestroy()
    {
        if (resetDefaultsButton != null)
        {
            resetDefaultsButton.onClick.RemoveListener(
                ResetDefaults);
        }
    }
}
