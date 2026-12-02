
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class MicrophoneVolumeSettings : MonoBehaviour
{
    [SerializeField] private Slider microphoneVolumeSlider;
    [SerializeField] private TMP_Text volumeValueText;

    private const string SaveKey = "MicrophoneVolume";

    private void Start()
    {
        if (microphoneVolumeSlider == null)
        {
            Debug.LogWarning("[Microphone Settings] Slider missing.");
            return;
        }

        microphoneVolumeSlider.minValue = 0;
        microphoneVolumeSlider.maxValue = 100;
        microphoneVolumeSlider.wholeNumbers = true;

        float savedVolume = Mathf.Clamp(
            PlayerPrefs.GetFloat(SaveKey, 100f),
            0f, 100f);

        microphoneVolumeSlider.SetValueWithoutNotify(
            savedVolume);

        UpdateVolumeText(savedVolume);

        microphoneVolumeSlider.onValueChanged.AddListener(
            ChangeVolume);

        if (GameVoiceChat.Instance != null)
        {
            GameVoiceChat.Instance.ApplyMicrophoneVolume();
        }
    }

    private void Update()
    {
        if (microphoneVolumeSlider != null)
        {
            microphoneVolumeSlider.interactable =
                GameVoiceChat.VoiceChatEnabled;
        }
    }

    public void ChangeVolume(float value)
    {
        value = Mathf.Clamp(value, 0f, 100f);

        PlayerPrefs.SetFloat(SaveKey, value);
        PlayerPrefs.Save();

        UpdateVolumeText(value);

        if (GameVoiceChat.Instance != null)
        {
            GameVoiceChat.Instance.ApplyMicrophoneVolume();
        }

        Debug.Log(
            "[Microphone Settings] Volume: " + value + "%");
    }

    private void UpdateVolumeText(float value)
    {
        if (volumeValueText != null)
        {
            volumeValueText.text =
                Mathf.RoundToInt(value) + "%";
        }
    }

    private void OnDestroy()
    {
        if (microphoneVolumeSlider != null)
        {
            microphoneVolumeSlider.onValueChanged.RemoveListener(
                ChangeVolume);
        }
    }
}
