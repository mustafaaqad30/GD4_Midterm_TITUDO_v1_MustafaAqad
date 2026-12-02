
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Audio;
using TMPro;

public class MasterVolumeSettings : MonoBehaviour
{
    [SerializeField] private AudioMixer audioMixer;
    [SerializeField] private Slider masterVolumeSlider;
    [SerializeField] private TMP_Text volumeValueText;

    private const string SaveKey = "MasterVolume";

    private void Start()
    {
        masterVolumeSlider.minValue = 0;
        masterVolumeSlider.maxValue = 100;
        masterVolumeSlider.wholeNumbers = true;

        float savedVolume = Mathf.Clamp(
            PlayerPrefs.GetFloat(SaveKey, 100f), 0f, 100f);

        masterVolumeSlider.SetValueWithoutNotify(savedVolume);

        ApplyVolume(savedVolume);

        masterVolumeSlider.onValueChanged.AddListener(ChangeVolume);
    }

    public void ChangeVolume(float value)
    {
        ApplyVolume(value);

        PlayerPrefs.SetFloat(SaveKey, value);
        PlayerPrefs.Save();
    }

    private void ApplyVolume(float value)
    {
        float decibels = value <= 0f
            ? -80f
            : Mathf.Log10(value / 100f) * 20f;

        audioMixer.SetFloat("MasterVolume", decibels);

        if (volumeValueText != null)
            volumeValueText.text = Mathf.RoundToInt(value) + "%";
    }

    private void OnDestroy()
    {
        if (masterVolumeSlider != null)
            masterVolumeSlider.onValueChanged.RemoveListener(ChangeVolume);
    }
}
