
using System;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Unity.Services.Authentication;
using Unity.Services.Vivox;

public class MicrophoneTestSettings : MonoBehaviour
{
    public static MicrophoneTestSettings Instance
    {
        get;
        private set;
    }

    [Header("UI")]
    [SerializeField] private Button testMicrophoneButton;
    [SerializeField] private TMP_Text testButtonText;
    [SerializeField] private Slider microphoneLevelSlider;
    [SerializeField] private TMP_Text statusText;

    [Header("Settings")]
    [SerializeField] private GameObject audioPanel;
    [SerializeField] private float maximumTestDuration = 30f;
    [SerializeField] private float meterSpeed = 12f;

    private bool testing;
    private bool busy;
    private bool stopRequested;

    private string testChannel = "";
    private float testStartTime;
    private float currentLevel;

    private VivoxParticipant localParticipant;

    private Task currentOperation = Task.CompletedTask;

    private void Awake()
    {
        Instance = this;
    }

    private void Start()
    {
        if (testMicrophoneButton != null)
        {
            testMicrophoneButton.onClick.AddListener(
                ToggleMicrophoneTest);
        }

        if (microphoneLevelSlider != null)
        {
            microphoneLevelSlider.minValue = 0f;
            microphoneLevelSlider.maxValue = 1f;
            microphoneLevelSlider.wholeNumbers = false;
            microphoneLevelSlider.interactable = false;
            microphoneLevelSlider.value = 0f;
        }

        UpdateUI();
        SetStatus("Microphone test inactive");
    }

    private void Update()
    {
        bool panelOpen =
            audioPanel != null &&
            audioPanel.activeInHierarchy;

        if ((testing || busy) &&
            (!panelOpen ||
             !GameVoiceChat.VoiceChatEnabled ||
             GameVoiceChat.MicrophoneVolume <= 0f))
        {
            RequestStop();
        }

        if (testing &&
            Time.unscaledTime - testStartTime >=
                maximumTestDuration)
        {
            RequestStop();
        }

        float targetLevel = 0f;

        if (testing && localParticipant != null)
        {
            targetLevel = Mathf.Clamp01(
                (float)localParticipant.AudioEnergy);
        }

        currentLevel = Mathf.Lerp(
            currentLevel,
            targetLevel,
            Time.unscaledDeltaTime * meterSpeed);

        if (microphoneLevelSlider != null)
        {
            microphoneLevelSlider.SetValueWithoutNotify(
                currentLevel);
        }

        UpdateUI();
    }

    // =====================================
    // TEST BUTTON
    // =====================================

    public void ToggleMicrophoneTest()
    {
        if (testing || busy)
        {
            RequestStop();
            return;
        }

        currentOperation = StartMicrophoneTestAsync();
    }

    // =====================================
    // START TEST
    // =====================================

    private async Task StartMicrophoneTestAsync()
    {
        if (!GameVoiceChat.VoiceChatEnabled)
            return;

        if (GameVoiceChat.MicrophoneVolume <= 0f)
        {
            SetStatus("Increase microphone volume first");
            return;
        }

        if (GameVoiceChat.Instance != null &&
            GameVoiceChat.Instance.IsConnected)
        {
            SetStatus("Test unavailable during match");
            return;
        }

        busy = true;
        stopRequested = false;

        UpdateUI();
        SetStatus("Connecting microphone test...");

        bool subscribed = false;

        try
        {
            await GameVoiceChat
                .EnsureVivoxInitializedAsync();

            if (stopRequested)
                return;

            if (!AuthenticationService.Instance.IsSignedIn)
            {
                await AuthenticationService.Instance
                    .SignInAnonymouslyAsync();
            }

            if (stopRequested)
                return;

            if (!VivoxService.Instance.IsLoggedIn)
            {
                await VivoxService.Instance.LoginAsync(
                    new LoginOptions
                    {
                        DisplayName = PlayerSession.PlayerName
                    });
            }

            if (stopRequested)
                return;

            if (VivoxService.Instance.ActiveChannels.Count > 0)
            {
                SetStatus("Leave voice room before testing");
                return;
            }

            VivoxService.Instance.MuteInputDevice();

            // Apply selected microphone.

            var device =
                GameVoiceChat.GetSavedMicrophoneDevice();

            if (device != null)
            {
                await VivoxService.Instance
                    .SetActiveInputDeviceAsync(device);
            }

            if (stopRequested)
                return;

            VivoxService.Instance.MuteInputDevice();

            // Apply microphone volume.

            int volume = Mathf.RoundToInt(
                Mathf.Lerp(
                    -50f,
                    0f,
                    GameVoiceChat.MicrophoneVolume / 100f));

            VivoxService.Instance
                .SetInputDeviceVolume(volume);

            // Create a unique echo channel.

            testChannel =
                "titudo_mictest_" +
                Guid.NewGuid().ToString("N");

            var joined =
                new TaskCompletionSource<bool>();

            void OnChannelJoined(string channelName)
            {
                if (channelName == testChannel)
                {
                    joined.TrySetResult(true);
                }
            }

            VivoxService.Instance.ChannelJoined +=
                OnChannelJoined;

            VivoxService.Instance.ParticipantAddedToChannel +=
                OnParticipantAdded;

            subscribed = true;

            try
            {
                await VivoxService.Instance
                    .JoinEchoChannelAsync(
                        testChannel,
                        ChatCapability.AudioOnly);

                Task completed = await Task.WhenAny(
                    joined.Task,
                    Task.Delay(10000));

                if (completed != joined.Task &&
                    !VivoxService.Instance.ActiveChannels
                        .ContainsKey(testChannel))
                {
                    throw new TimeoutException(
                        "Microphone test connection timed out.");
                }
            }
            finally
            {
                VivoxService.Instance.ChannelJoined -=
                    OnChannelJoined;
            }

            if (stopRequested)
                return;

            if (VivoxService.Instance.ActiveChannels
                .TryGetValue(testChannel, out var participants))
            {
                localParticipant =
                    participants.FirstOrDefault(
                        participant => participant.IsSelf);
            }

            VivoxService.Instance.UnmuteOutputDevice();
            VivoxService.Instance.UnmuteInputDevice();

            testing = true;
            testStartTime = Time.unscaledTime;

            SetStatus("Speak now - listen to your voice");

            Debug.Log("[Microphone Test] Started.");
        }
        catch (Exception ex)
        {
            SetStatus("Microphone test failed");

            Debug.LogError("[Microphone Test] " + ex);
        }
        finally
        {
            if (subscribed)
            {
                VivoxService.Instance.ParticipantAddedToChannel -=
                    OnParticipantAdded;
            }

            if (!testing || stopRequested)
            {
                await CleanupTestAsync();
            }

            busy = false;

            UpdateUI();
        }
    }

    // =====================================
    // PARTICIPANT / AUDIO LEVEL
    // =====================================

    private void OnParticipantAdded(
        VivoxParticipant participant)
    {
        if (participant.IsSelf &&
            participant.ChannelName == testChannel)
        {
            localParticipant = participant;
        }
    }

    // =====================================
    // STOP TEST
    // =====================================

    public void RequestStop()
    {
        if (!testing && !busy)
            return;

        stopRequested = true;

        if (testing)
        {
            VivoxService.Instance.MuteInputDevice();
            VivoxService.Instance.MuteOutputDevice();
        }

        if (!busy)
        {
            currentOperation =
                StopMicrophoneTestAsync();
        }
    }

    public async Task StopAndWaitAsync()
    {
        RequestStop();

        await currentOperation;

        if (!string.IsNullOrEmpty(testChannel))
        {
            await CleanupTestAsync();
        }
    }

    private async Task StopMicrophoneTestAsync()
    {
        busy = true;
        testing = false;

        SetStatus("Stopping microphone test...");

        try
        {
            await CleanupTestAsync();

            SetStatus("Microphone test inactive");
        }
        finally
        {
            busy = false;
            UpdateUI();
        }
    }

    private async Task CleanupTestAsync()
    {
        testing = false;
        localParticipant = null;
        currentLevel = 0f;

        if (microphoneLevelSlider != null)
        {
            microphoneLevelSlider.value = 0f;
        }

        string channel = testChannel;

        if (string.IsNullOrEmpty(channel))
            return;

        try
        {
            if (VivoxService.Instance.IsLoggedIn)
            {
                VivoxService.Instance.MuteInputDevice();
                VivoxService.Instance.MuteOutputDevice();

                // Leave only the test channel.

                if (VivoxService.Instance.ActiveChannels
                    .ContainsKey(channel))
                {
                    await VivoxService.Instance
                        .LeaveChannelAsync(channel);
                }
            }

            testChannel = "";

            Debug.Log("[Microphone Test] Stopped.");
        }
        catch (Exception ex)
        {
            Debug.LogError(
                "[Microphone Test] Cleanup: " + ex);
        }
    }

    // =====================================
    // UI
    // =====================================

    private void UpdateUI()
    {
        if (testButtonText != null)
        {
            testButtonText.text =
                testing ? "Stop Test" :
                busy ? "Please Wait..." :
                "Start Test";
        }

        if (testMicrophoneButton != null)
        {
            bool inMatch =
                GameVoiceChat.Instance != null &&
                GameVoiceChat.Instance.IsConnected;

            testMicrophoneButton.interactable =
                !busy &&
                !inMatch &&
                GameVoiceChat.VoiceChatEnabled &&
                GameVoiceChat.MicrophoneVolume > 0f;
        }
    }

    private void SetStatus(string message)
    {
        if (statusText != null)
        {
            statusText.text = message;
        }
    }

    private void OnDisable()
    {
        RequestStop();
    }

    private void OnDestroy()
    {
        RequestStop();

        if (testMicrophoneButton != null)
        {
            testMicrophoneButton.onClick.RemoveListener(
                ToggleMicrophoneTest);
        }

        if (Instance == this)
        {
            Instance = null;
        }
    }
}
