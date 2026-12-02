
using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Audio;
using TMPro;
using Unity.Services.Vivox;

public class AudioResetDefaults : MonoBehaviour
{
    [Header("Reset Button")]
    [SerializeField] private Button resetDefaultsButton;

    [Header("Audio Mixer")]
    [SerializeField] private AudioMixer audioMixer;

    [Header("Volume Sliders")]
    [SerializeField] private Slider masterVolumeSlider;
    [SerializeField] private Slider musicVolumeSlider;
    [SerializeField] private Slider sfxVolumeSlider;
    [SerializeField] private Slider microphoneVolumeSlider;

    [Header("Voice Chat")]
    [SerializeField] private TMP_Dropdown voiceChatDropdown;
    [SerializeField] private TMP_Dropdown microphoneDeviceDropdown;

    [Header("Default Values")]
    [SerializeField] private float defaultMasterVolume = 100f;
    [SerializeField] private float defaultMusicVolume = 30f;
    [SerializeField] private float defaultSFXVolume = 100f;
    [SerializeField] private float defaultMicrophoneVolume = 100f;

    private bool resetting;

    private void Start()
    {
        if (resetDefaultsButton != null)
        {
            resetDefaultsButton.onClick.AddListener(
                ResetDefaults);
        }
    }

    public async void ResetDefaults()
    {
        if (resetting)
            return;

        resetting = true;

        if (resetDefaultsButton != null)
            resetDefaultsButton.interactable = false;

        try
        {
            // Stop microphone testing.

            if (MicrophoneTestSettings.Instance != null)
            {
                await MicrophoneTestSettings.Instance
                    .StopAndWaitAsync();
            }

            if (this == null)
                return;

            // Reset saved audio settings.

            PlayerPrefs.SetFloat(
                "MasterVolume", defaultMasterVolume);

            PlayerPrefs.SetFloat(
                "MusicVolume", defaultMusicVolume);

            PlayerPrefs.SetFloat(
                "SFXVolume", defaultSFXVolume);

            PlayerPrefs.SetFloat(
                "MicrophoneVolume", defaultMicrophoneVolume);

            PlayerPrefs.SetInt("VoiceChatEnabled", 1);

            PlayerPrefs.DeleteKey(
                GameVoiceChat.MicrophoneDeviceKey);

            // Reset volume sliders.

            ResetSlider(
                masterVolumeSlider, defaultMasterVolume);

            ResetSlider(
                musicVolumeSlider, defaultMusicVolume);

            ResetSlider(
                sfxVolumeSlider, defaultSFXVolume);

            ResetSlider(
                microphoneVolumeSlider,
                defaultMicrophoneVolume);

            // Apply Audio Mixer settings.

            ApplyMixerVolume(
                "MasterVolume", defaultMasterVolume);

            ApplyMixerVolume(
                "MusicVolume", defaultMusicVolume);

            ApplyMixerVolume(
                "SFXVolume", defaultSFXVolume);

            // Reset Voice Chat to ON.

            if (voiceChatDropdown != null)
            {
                voiceChatDropdown.value = 0;
                voiceChatDropdown.RefreshShownValue();
            }

            // Apply voice settings.

            if (GameVoiceChat.Instance != null)
            {
                GameVoiceChat.Instance.ApplyVoiceChatSetting();

                GameVoiceChat.Instance.ApplyMicrophoneVolume();
            }

            // Reset microphone device.

            await ResetMicrophoneDeviceAsync();

            PlayerPrefs.Save();

            Debug.Log("[Audio Settings] Defaults restored.");
        }
        catch (Exception ex)
        {
            Debug.LogError(
                "[Audio Settings] Reset failed: " + ex);
        }
        finally
        {
            PlayerPrefs.Save();

            resetting = false;

            if (resetDefaultsButton != null)
                resetDefaultsButton.interactable = true;
        }
    }

    private void ResetSlider(Slider slider, float value)
    {
        if (slider == null)
            return;

        slider.value = value;
    }

    private void ApplyMixerVolume(
        string parameter, float value)
    {
        if (audioMixer == null)
            return;

        value = Mathf.Clamp(value, 0f, 100f);

        float decibels = value <= 0f
            ? -80f
            : Mathf.Log10(value / 100f) * 20f;

        audioMixer.SetFloat(parameter, decibels);
    }

    private async System.Threading.Tasks.Task
        ResetMicrophoneDeviceAsync()
    {
        await GameVoiceChat.EnsureVivoxInitializedAsync();

        if (this == null)
            return;

        PlayerPrefs.DeleteKey(
            GameVoiceChat.MicrophoneDeviceKey);

        var defaultDevice =
            GameVoiceChat.GetSavedMicrophoneDevice();

        if (defaultDevice == null)
            return;

        if (GameVoiceChat.Instance != null)
        {
            await GameVoiceChat.Instance
                .SetMicrophoneDeviceAsync(
                    defaultDevice.DeviceID);
        }
        else if (VivoxService.Instance.IsLoggedIn)
        {
            VivoxService.Instance.MuteInputDevice();

            await VivoxService.Instance
                .SetActiveInputDeviceAsync(defaultDevice);

            VivoxService.Instance.MuteInputDevice();
        }

        PlayerPrefs.DeleteKey(
            GameVoiceChat.MicrophoneDeviceKey);

        if (microphoneDeviceDropdown != null)
        {
            string deviceName = defaultDevice.DeviceName;

            if (deviceName == "Default System Device")
                deviceName = "Default Microphone";

            int index =
                microphoneDeviceDropdown.options.FindIndex(
                    option => option.text == deviceName);

            if (index >= 0)
            {
                microphoneDeviceDropdown
                    .SetValueWithoutNotify(index);

                microphoneDeviceDropdown
                    .RefreshShownValue();
            }
        }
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
