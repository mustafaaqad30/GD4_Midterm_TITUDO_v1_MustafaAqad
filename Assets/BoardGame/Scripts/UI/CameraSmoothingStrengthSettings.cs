
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class CameraSmoothingStrengthSettings : MonoBehaviour
{
    [SerializeField] private Slider smoothingStrengthSlider;
    [SerializeField] private TMP_Text strengthValueText;

    public const string SaveKey = "CameraSmoothingStrength";
    public const float DefaultStrength = 50f;

    public static float CurrentStrength =>
        Mathf.Clamp(
            PlayerPrefs.GetFloat(
                SaveKey, DefaultStrength),
            0f, 100f);

    public static float SmoothnessMultiplier =>
        Mathf.Pow(
            4f,
            (50f - CurrentStrength) / 50f);

    private void Start()
    {
        if (smoothingStrengthSlider == null)
            return;

        smoothingStrengthSlider.minValue = 0f;
        smoothingStrengthSlider.maxValue = 100f;
        smoothingStrengthSlider.wholeNumbers = true;

        smoothingStrengthSlider.SetValueWithoutNotify(
            CurrentStrength);

        UpdateValueText(CurrentStrength);

        smoothingStrengthSlider.onValueChanged.AddListener(
            ChangeStrength);

        UpdateInteractable();
    }

    private void Update()
    {
        UpdateInteractable();
    }

    private void UpdateInteractable()
    {
        if (smoothingStrengthSlider != null)
        {
            smoothingStrengthSlider.interactable =
                CameraSmoothingSettings.IsEnabled;
        }
    }

    public void ChangeStrength(float value)
    {
        value = Mathf.Clamp(value, 0f, 100f);

        PlayerPrefs.SetFloat(SaveKey, value);
        PlayerPrefs.Save();

        UpdateValueText(value);

        Debug.Log(
            "[Controls] Camera Smoothing Strength: " +
            value + "%");
    }

    private void UpdateValueText(float value)
    {
        if (strengthValueText != null)
        {
            strengthValueText.text =
                Mathf.RoundToInt(value) + "%";
        }
    }

    private void OnDestroy()
    {
        if (smoothingStrengthSlider != null)
        {
            smoothingStrengthSlider.onValueChanged
                .RemoveListener(ChangeStrength);
        }
    }
}
