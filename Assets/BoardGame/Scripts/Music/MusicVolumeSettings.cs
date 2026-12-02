
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Audio;
using TMPro;

public class MusicVolumeSettings : MonoBehaviour
{
    [SerializeField] private AudioMixer audioMixer;
    [SerializeField] private Slider musicVolumeSlider;
    [SerializeField] private TMP_Text volumeValueText;

    private const string SaveKey = "MusicVolume";

    private void Start()
    {
        musicVolumeSlider.minValue = 0;
        musicVolumeSlider.maxValue = 100;
        musicVolumeSlider.wholeNumbers = true;

        float savedVolume = Mathf.Clamp(
            PlayerPrefs.GetFloat(SaveKey, 30f), 0f, 100f);

        musicVolumeSlider.SetValueWithoutNotify(savedVolume);

        ApplyVolume(savedVolume);

        musicVolumeSlider.onValueChanged.AddListener(ChangeVolume);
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

        audioMixer.SetFloat("MusicVolume", decibels);

        if (volumeValueText != null)
            volumeValueText.text = Mathf.RoundToInt(value) + "%";
    }

    private void OnDestroy()
    {
        if (musicVolumeSlider != null)
            musicVolumeSlider.onValueChanged.RemoveListener(ChangeVolume);
    }
}
