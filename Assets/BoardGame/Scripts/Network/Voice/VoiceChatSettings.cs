
using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class VoiceChatSettings : MonoBehaviour
{
    [SerializeField] private TMP_Dropdown voiceChatDropdown;

    private const string SaveKey = "VoiceChatEnabled";

    private void Start()
    {
        if (voiceChatDropdown == null)
        {
            Debug.LogWarning(
                "[Voice Settings] Dropdown is missing.");

            return;
        }

        voiceChatDropdown.ClearOptions();

        voiceChatDropdown.AddOptions(
            new List<string>
            {
                "On",
                "Off"
            });

        bool enabled =
            PlayerPrefs.GetInt(SaveKey, 1) == 1;

        voiceChatDropdown.SetValueWithoutNotify(
            enabled ? 0 : 1);

        voiceChatDropdown.RefreshShownValue();

        voiceChatDropdown.onValueChanged.AddListener(
            ChangeVoiceChat);
    }

    public void ChangeVoiceChat(int index)
    {
        bool enabled = index == 0;

        PlayerPrefs.SetInt(
            SaveKey,
            enabled ? 1 : 0);

        PlayerPrefs.Save();

        if (GameVoiceChat.Instance != null)
        {
            GameVoiceChat.Instance.ApplyVoiceChatSetting();
        }

        Debug.Log(
            "[Voice Settings] Voice Chat: " +
            (enabled ? "ON" : "OFF"));
    }

    private void OnDestroy()
    {
        if (voiceChatDropdown != null)
        {
            voiceChatDropdown.onValueChanged.RemoveListener(
                ChangeVoiceChat);
        }
    }
}
