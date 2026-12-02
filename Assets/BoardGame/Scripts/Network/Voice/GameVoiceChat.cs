
using System;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using Unity.Services.Core;
using Unity.Services.Authentication;
using Unity.Services.Vivox;

public class GameVoiceChat : MonoBehaviour
{
    public static GameVoiceChat Instance { get; private set; }

    public bool IsConnected { get; private set; }
    public bool MicrophoneEnabled { get; private set; }
    public bool OpponentMuted { get; private set; }

    public static bool VoiceChatEnabled =>
        PlayerPrefs.GetInt("VoiceChatEnabled", 1) == 1;

    public static float MicrophoneVolume =>
        Mathf.Clamp(
            PlayerPrefs.GetFloat("MicrophoneVolume", 100f),
            0f, 100f);

    public const string MicrophoneDeviceKey =
        "MicrophoneDevice";

    public string Status { get; private set; } =
        "Voice offline";

    public event Action OnVoiceStateChanged;

    private string currentChannel = "";
    private bool busy;
    private bool switchingDevice;
    private int operationVersion;

    private static Task initializationTask;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }

        Instance = this;
    }

    // =====================================
    // VIVOX INITIALIZATION
    // =====================================

    public static async Task EnsureVivoxInitializedAsync()
    {
        if (initializationTask == null ||
            initializationTask.IsFaulted ||
            initializationTask.IsCanceled)
        {
            initializationTask = InitializeServicesAsync();
        }

        await initializationTask;
    }

    private static async Task InitializeServicesAsync()
    {
        if (UnityServices.State !=
            ServicesInitializationState.Initialized)
        {
            await UnityServices.InitializeAsync();
        }

        await VivoxService.Instance.InitializeAsync();
    }

    // =====================================
    // JOIN VOICE ROOM
    // =====================================

    public async void JoinRoom(string roomCode)
    {
        if (busy ||
            switchingDevice ||
            string.IsNullOrWhiteSpace(roomCode))
        {
            return;
        }

        busy = true;

        int version = ++operationVersion;

        try
        {
            // Stop microphone testing before joining.

            if (MicrophoneTestSettings.Instance != null)
            {
                await MicrophoneTestSettings.Instance
                    .StopAndWaitAsync();
            }

            if (version != operationVersion)
                return;

            SetStatus("Connecting voice...");

            await EnsureVivoxInitializedAsync();

            if (version != operationVersion)
                return;

            if (!AuthenticationService.Instance.IsSignedIn)
            {
                await AuthenticationService.Instance
                    .SignInAnonymouslyAsync();
            }

            if (version != operationVersion)
                return;

            if (!VivoxService.Instance.IsLoggedIn)
            {
                await VivoxService.Instance.LoginAsync(
                    new LoginOptions
                    {
                        DisplayName = PlayerSession.PlayerName
                    });
            }

            if (version != operationVersion)
                return;

            // Keep microphone muted during connection.

            VivoxService.Instance.MuteInputDevice();
            VivoxService.Instance.MuteOutputDevice();

            MicrophoneEnabled = false;

            // Clean up any remaining microphone test channels.

            var testChannels = VivoxService.Instance
                .ActiveChannels.Keys
                .Where(channel =>
                    channel.StartsWith(
                        "titudo_mictest_",
                        StringComparison.Ordinal))
                .ToArray();

            foreach (string testChannel in testChannels)
            {
                await VivoxService.Instance
                    .LeaveChannelAsync(testChannel);
            }

            if (version != operationVersion)
                return;

            await ApplySavedMicrophoneDeviceAsync();

            if (version != operationVersion)
                return;

            ApplyMicrophoneVolume();

            string channel =
                "titudo_" + roomCode.Trim().ToUpperInvariant();

            if (!string.IsNullOrEmpty(currentChannel) &&
                currentChannel != channel)
            {
                if (VivoxService.Instance.ActiveChannels
                    .ContainsKey(currentChannel))
                {
                    await VivoxService.Instance
                        .LeaveChannelAsync(currentChannel);
                }
            }

            if (version != operationVersion)
                return;

            currentChannel = channel;

            if (!VivoxService.Instance.ActiveChannels
                .ContainsKey(channel))
            {
                await VivoxService.Instance
                    .JoinGroupChannelAsync(
                        channel,
                        ChatCapability.AudioOnly);
            }

            if (version != operationVersion)
            {
                if (VivoxService.Instance.ActiveChannels
                    .ContainsKey(channel))
                {
                    await VivoxService.Instance
                        .LeaveChannelAsync(channel);
                }

                return;
            }

            IsConnected = true;

            ApplyVoiceChatSetting();
        }
        catch (Exception ex)
        {
            Debug.LogError("[Vivox] " + ex);

            IsConnected = false;
            MicrophoneEnabled = false;

            if (IsVivoxLoggedIn())
            {
                VivoxService.Instance.MuteInputDevice();
                VivoxService.Instance.MuteOutputDevice();
            }

            SetStatus("Voice failed: " + ex.Message);
        }
        finally
        {
            busy = false;
        }
    }

    // =====================================
    // VOICE CHAT ON / OFF
    // =====================================

    public void ApplyVoiceChatSetting()
    {
        if (!IsVivoxLoggedIn())
            return;

        try
        {
            VivoxService.Instance.MuteInputDevice();

            MicrophoneEnabled = false;

            ApplyMicrophoneVolume();

            if (VoiceChatEnabled && IsConnected)
            {
                VivoxService.Instance.UnmuteOutputDevice();

                OpponentMuted = false;

                SetStatus("Voice Chat ON - Mic OFF");
            }
            else
            {
                VivoxService.Instance.MuteOutputDevice();

                OpponentMuted = true;

                SetStatus("Voice Chat OFF");
            }
        }
        catch (Exception ex)
        {
            Debug.LogError("[Vivox] Settings: " + ex);
        }
    }

    // =====================================
    // MICROPHONE DEVICE
    // =====================================

    public static VivoxInputDevice GetSavedMicrophoneDevice()
    {
        var devices =
            VivoxService.Instance.AvailableInputDevices;

        string savedId = PlayerPrefs.GetString(
            MicrophoneDeviceKey, "");

        var savedDevice = devices.FirstOrDefault(
            device =>
                device.DeviceID == savedId &&
                device.DeviceName != "No Device");

        if (savedDevice != null)
            return savedDevice;

        var defaultDevice = devices.FirstOrDefault(
            device => string.Equals(
                device.DeviceName,
                "Default System Device",
                StringComparison.OrdinalIgnoreCase));

        if (defaultDevice != null)
            return defaultDevice;

        var communicationDevice = devices.FirstOrDefault(
            device => string.Equals(
                device.DeviceName,
                "Default Communication Device",
                StringComparison.OrdinalIgnoreCase));

        if (communicationDevice != null)
            return communicationDevice;

        var activeDevice =
            VivoxService.Instance.ActiveInputDevice;

        if (activeDevice != null)
        {
            var availableActiveDevice =
                devices.FirstOrDefault(
                    device =>
                        device.DeviceID ==
                        activeDevice.DeviceID &&
                        device.DeviceName != "No Device");

            if (availableActiveDevice != null)
                return availableActiveDevice;
        }

        return devices.FirstOrDefault(
            device => device.DeviceName != "No Device");
    }

    public async Task ApplySavedMicrophoneDeviceAsync()
    {
        if (!IsVivoxLoggedIn())
            return;

        try
        {
            VivoxService.Instance.MuteInputDevice();

            MicrophoneEnabled = false;

            VivoxInputDevice device =
                GetSavedMicrophoneDevice();

            if (device != null)
            {
                await VivoxService.Instance
                    .SetActiveInputDeviceAsync(device);

                Debug.Log(
                    "[Vivox] Microphone Device: " +
                    device.DeviceName);
            }
        }
        catch (Exception ex)
        {
            Debug.LogError(
                "[Vivox] Microphone Device: " + ex);
        }
        finally
        {
            if (IsVivoxLoggedIn())
            {
                VivoxService.Instance.MuteInputDevice();

                MicrophoneEnabled = false;

                ApplyMicrophoneVolume();
            }
        }
    }

    public async Task SetMicrophoneDeviceAsync(
        string deviceId)
    {
        if (switchingDevice || busy)
        {
            throw new InvalidOperationException(
                "Voice service is busy.");
        }

        switchingDevice = true;

        try
        {
            // Stop testing before changing the microphone.

            if (MicrophoneTestSettings.Instance != null)
            {
                await MicrophoneTestSettings.Instance
                    .StopAndWaitAsync();
            }

            await EnsureVivoxInitializedAsync();

            var device = VivoxService.Instance
                .AvailableInputDevices
                .FirstOrDefault(
                    item =>
                        item.DeviceID == deviceId &&
                        item.DeviceName != "No Device");

            if (device == null)
            {
                throw new InvalidOperationException(
                    "Microphone is unavailable.");
            }

            if (IsVivoxLoggedIn())
            {
                VivoxService.Instance.MuteInputDevice();

                MicrophoneEnabled = false;

                await VivoxService.Instance
                    .SetActiveInputDeviceAsync(device);

                VivoxService.Instance.MuteInputDevice();

                ApplyMicrophoneVolume();
            }

            PlayerPrefs.SetString(
                MicrophoneDeviceKey,
                device.DeviceID);

            PlayerPrefs.Save();

            Debug.Log(
                "[Vivox] Selected Microphone: " +
                device.DeviceName);

            OnVoiceStateChanged?.Invoke();
        }
        finally
        {
            switchingDevice = false;
        }
    }

    // =====================================
    // MICROPHONE VOLUME
    // =====================================

    public void SetMicrophoneVolume(float value)
    {
        value = Mathf.Clamp(value, 0f, 100f);

        PlayerPrefs.SetFloat(
            "MicrophoneVolume", value);

        PlayerPrefs.Save();

        ApplyMicrophoneVolume();
    }

    public void ApplyMicrophoneVolume()
    {
        if (!IsVivoxLoggedIn())
            return;

        try
        {
            float volume = MicrophoneVolume;

            int vivoxVolume = Mathf.RoundToInt(
                Mathf.Lerp(
                    -50f,
                    0f,
                    volume / 100f));

            VivoxService.Instance
                .SetInputDeviceVolume(vivoxVolume);

            if (volume <= 0f)
            {
                VivoxService.Instance.MuteInputDevice();

                MicrophoneEnabled = false;
            }

            Debug.Log(
                "[Vivox] Microphone Volume: " +
                volume + "%");

            OnVoiceStateChanged?.Invoke();
        }
        catch (Exception ex)
        {
            Debug.LogError(
                "[Vivox] Microphone Volume: " + ex);
        }
    }

    // =====================================
    // MICROPHONE TOGGLE
    // =====================================

    public void ToggleMicrophone()
    {
        if (!IsConnected ||
            !VoiceChatEnabled ||
            switchingDevice ||
            busy)
        {
            return;
        }

        try
        {
            if (MicrophoneEnabled)
            {
                VivoxService.Instance.MuteInputDevice();

                MicrophoneEnabled = false;
            }
            else
            {
                if (MicrophoneVolume <= 0f)
                {
                    SetStatus(
                        "Microphone volume is 0%");

                    return;
                }

                ApplyMicrophoneVolume();

                VivoxService.Instance.UnmuteInputDevice();

                MicrophoneEnabled = true;
            }

            SetStatus(
                MicrophoneEnabled
                    ? "Microphone ON"
                    : "Microphone OFF");
        }
        catch (Exception ex)
        {
            Debug.LogError(
                "[Vivox] Microphone: " + ex);
        }
    }

    // =====================================
    // OPPONENT MUTE
    // =====================================

    public void ToggleOpponentMute()
    {
        if (!IsConnected ||
            !VoiceChatEnabled ||
            busy)
        {
            return;
        }

        try
        {
            if (OpponentMuted)
            {
                VivoxService.Instance.UnmuteOutputDevice();

                OpponentMuted = false;
            }
            else
            {
                VivoxService.Instance.MuteOutputDevice();

                OpponentMuted = true;
            }

            SetStatus(
                OpponentMuted
                    ? "Opponent muted"
                    : "Opponent unmuted");
        }
        catch (Exception ex)
        {
            Debug.LogError(
                "[Vivox] Speaker: " + ex);
        }
    }

    // =====================================
    // LEAVE VOICE ROOM
    // =====================================

    public async void LeaveRoom()
    {
        ++operationVersion;

        IsConnected = false;
        MicrophoneEnabled = false;
        OpponentMuted = false;

        string channel = currentChannel;

        currentChannel = "";

        try
        {
            if (IsVivoxLoggedIn())
            {
                VivoxService.Instance.MuteInputDevice();
                VivoxService.Instance.MuteOutputDevice();

                if (!string.IsNullOrEmpty(channel) &&
                    VivoxService.Instance.ActiveChannels
                        .ContainsKey(channel))
                {
                    await VivoxService.Instance
                        .LeaveChannelAsync(channel);
                }
            }
        }
        catch (Exception ex)
        {
            Debug.LogError(
                "[Vivox] Leave: " + ex);
        }

        SetStatus("Voice disconnected");
    }

    // =====================================
    // HELPERS
    // =====================================

    private static bool IsVivoxLoggedIn()
    {
        return initializationTask != null &&
               initializationTask.Status ==
                   TaskStatus.RanToCompletion &&
               VivoxService.Instance.IsLoggedIn;
    }

    private void SetStatus(string value)
    {
        Status = value;

        Debug.Log("[Vivox] " + value);

        OnVoiceStateChanged?.Invoke();
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            LeaveRoom();

            Instance = null;
        }
    }
}
