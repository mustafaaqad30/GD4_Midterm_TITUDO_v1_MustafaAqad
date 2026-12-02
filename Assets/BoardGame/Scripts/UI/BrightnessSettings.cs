
using UnityEngine;
using UnityEngine.UI;

public class BrightnessSettings : MonoBehaviour
{
    [SerializeField] private Slider brightnessSlider;

    private const string SaveKey = "Brightness";

    private void Start()
    {
        if (brightnessSlider == null)
            return;

        brightnessSlider.minValue = 0;
        brightnessSlider.maxValue = 100;
        brightnessSlider.wholeNumbers = true;

        float savedValue = Mathf.Clamp(
            PlayerPrefs.GetFloat(SaveKey, 50f),
            0f,
            100f
        );

        brightnessSlider.SetValueWithoutNotify(savedValue);

        brightnessSlider.onValueChanged.AddListener(
            ChangeBrightness
        );
    }

    public void ChangeBrightness(float value)
    {
        PlayerPrefs.SetFloat(SaveKey, value);

        if (GraphicsSettingsManager.Instance != null)
        {
            GraphicsSettingsManager.Instance
                .ApplyBrightness();
        }
    }

    private void OnDestroy()
    {
        if (brightnessSlider != null)
        {
            brightnessSlider.onValueChanged.RemoveListener(
                ChangeBrightness
            );
        }

        PlayerPrefs.Save();
    }
}
