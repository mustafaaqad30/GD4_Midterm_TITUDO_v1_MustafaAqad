
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class MouseSensitivitySettings : MonoBehaviour
{
    [SerializeField] private Slider mouseSensitivitySlider;
    [SerializeField] private TMP_Text sensitivityValueText;

    public const string SaveKey = "MouseSensitivity";
    public const float DefaultSensitivity = 50f;

    public static float CurrentSensitivity =>
        Mathf.Clamp(
            PlayerPrefs.GetFloat(
                SaveKey, DefaultSensitivity),
            1f, 100f);

    public static float SensitivityMultiplier =>
        CurrentSensitivity / DefaultSensitivity;

    private void Start()
    {
        if (mouseSensitivitySlider == null)
        {
            Debug.LogWarning(
                "[Controls] Mouse Sensitivity Slider missing.");

            return;
        }

        mouseSensitivitySlider.minValue = 1f;
        mouseSensitivitySlider.maxValue = 100f;
        mouseSensitivitySlider.wholeNumbers = true;

        float savedValue = CurrentSensitivity;

        mouseSensitivitySlider.SetValueWithoutNotify(
            savedValue);

        UpdateValueText(savedValue);

        mouseSensitivitySlider.onValueChanged.AddListener(
            ChangeSensitivity);
    }

    public void ChangeSensitivity(float value)
    {
        value = Mathf.Clamp(value, 1f, 100f);

        PlayerPrefs.SetFloat(SaveKey, value);
        PlayerPrefs.Save();

        UpdateValueText(value);

        Debug.Log(
            "[Controls] Mouse Sensitivity: " + value + "%");
    }

    private void UpdateValueText(float value)
    {
        if (sensitivityValueText != null)
        {
            sensitivityValueText.text =
                Mathf.RoundToInt(value) + "%";
        }
    }

    private void OnDestroy()
    {
        if (mouseSensitivitySlider != null)
        {
            mouseSensitivitySlider.onValueChanged
                .RemoveListener(ChangeSensitivity);
        }
    }
}
