
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Audio;
using TMPro;

public class SFXVolumeSettings : MonoBehaviour
{
    [SerializeField] private AudioMixer audioMixer;
    [SerializeField] private Slider sfxVolumeSlider;
    [SerializeField] private TMP_Text volumeValueText;

    private const string SaveKey = "SFXVolume";

    private void Start()
    {
        sfxVolumeSlider.minValue = 0;
        sfxVolumeSlider.maxValue = 100;
        sfxVolumeSlider.wholeNumbers = true;

        float savedVolume = Mathf.Clamp(
            PlayerPrefs.GetFloat(SaveKey, 100f), 0f, 100f);

        sfxVolumeSlider.SetValueWithoutNotify(savedVolume);

        ApplyVolume(savedVolume);

        sfxVolumeSlider.onValueChanged.AddListener(ChangeVolume);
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

        audioMixer.SetFloat("SFXVolume", decibels);

        if (volumeValueText != null)
            volumeValueText.text = Mathf.RoundToInt(value) + "%";
    }

    private void OnDestroy()
    {
        if (sfxVolumeSlider != null)
            sfxVolumeSlider.onValueChanged.RemoveListener(ChangeVolume);
    }
}
