
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class VoiceChatUI : MonoBehaviour
{
    [Header("Voice Buttons")]
    [SerializeField] private Button microphoneButton;
    [SerializeField] private Button muteOpponentButton;

    [Header("Button Labels")]
    [SerializeField] private TMP_Text microphoneText;
    [SerializeField] private TMP_Text muteOpponentText;

    private GameVoiceChat voiceChat;

    private void Start()
    {
        if (microphoneButton != null)
        {
            microphoneButton.onClick.AddListener(
                ToggleMicrophone);
        }

        if (muteOpponentButton != null)
        {
            muteOpponentButton.onClick.AddListener(
                ToggleOpponentMute);
        }

        FindVoiceChat();

        UpdateUI();
    }

    private void Update()
    {
        if (voiceChat == null)
            FindVoiceChat();

        UpdateUI();
    }

    private void FindVoiceChat()
    {
        voiceChat = GameVoiceChat.Instance;
    }

    private void ToggleMicrophone()
    {
        if (voiceChat == null ||
            !GameVoiceChat.VoiceChatEnabled)
        {
            return;
        }

        voiceChat.ToggleMicrophone();

        UpdateUI();
    }

    private void ToggleOpponentMute()
    {
        if (voiceChat == null ||
            !GameVoiceChat.VoiceChatEnabled)
        {
            return;
        }

        voiceChat.ToggleOpponentMute();

        UpdateUI();
    }

    private void UpdateUI()
    {
        bool voiceEnabled =
            GameVoiceChat.VoiceChatEnabled;

        bool connected =
            voiceChat != null &&
            voiceChat.IsConnected &&
            voiceEnabled;

        if (microphoneButton != null)
            microphoneButton.interactable = connected;

        if (muteOpponentButton != null)
            muteOpponentButton.interactable = connected;

        if (microphoneText != null)
        {
            microphoneText.text = !connected
                ? "MIC OFF"
                : voiceChat.MicrophoneEnabled
                    ? "MIC ON"
                    : "MIC OFF";
        }

        if (muteOpponentText != null)
        {
            muteOpponentText.text = !voiceEnabled
                ? "VOICE OFF"
                : !connected
                    ? "MUTE"
                    : voiceChat.OpponentMuted
                        ? "UNMUTE"
                        : "MUTE";
        }
    }

    private void OnDestroy()
    {
        if (microphoneButton != null)
        {
            microphoneButton.onClick.RemoveListener(
                ToggleMicrophone);
        }

        if (muteOpponentButton != null)
        {
            muteOpponentButton.onClick.RemoveListener(
                ToggleOpponentMute);
        }
    }
}
