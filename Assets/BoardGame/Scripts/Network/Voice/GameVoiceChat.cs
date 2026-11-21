
using System;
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

    public string Status { get; private set; } = "Voice offline";

    public event Action OnVoiceStateChanged;

    private string currentChannel = "";
    private bool initialized;
    private bool busy;
    private int operationVersion;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }

        Instance = this;
    }

    public async void JoinRoom(string roomCode)
    {
        if (busy || string.IsNullOrWhiteSpace(roomCode))
            return;

        busy = true;
        int version = ++operationVersion;

        try
        {
            SetStatus("Connecting voice...");

            if (UnityServices.State !=
                ServicesInitializationState.Initialized)
            {
                await UnityServices.InitializeAsync();
            }

            if (!AuthenticationService.Instance.IsSignedIn)
            {
                await AuthenticationService.Instance
                    .SignInAnonymouslyAsync();
            }

            if (!initialized)
            {
                await VivoxService.Instance.InitializeAsync();
                initialized = true;
            }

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

            // Privacy: microphone starts muted.
            VivoxService.Instance.MuteInputDevice();

            MicrophoneEnabled = false;
            OpponentMuted = false;

            VivoxService.Instance.UnmuteOutputDevice();

            string channel =
                "titudo_" + roomCode.Trim().ToUpperInvariant();

            if (!string.IsNullOrEmpty(currentChannel) &&
                currentChannel != channel)
            {
                await VivoxService.Instance
                    .LeaveChannelAsync(currentChannel);
            }

            if (version != operationVersion)
                return;

            currentChannel = channel;

            await VivoxService.Instance.JoinGroupChannelAsync(
                channel,
                ChatCapability.AudioOnly);

            if (version != operationVersion)
            {
                await VivoxService.Instance
                    .LeaveChannelAsync(channel);
                return;
            }

            // Keep microphone off after joining.
            VivoxService.Instance.MuteInputDevice();

            IsConnected = true;
            SetStatus("Voice connected - Mic OFF");
        }
        catch (Exception ex)
        {
            Debug.LogError("[Vivox] " + ex);
            IsConnected = false;
            SetStatus("Voice failed: " + ex.Message);
        }
        finally
        {
            busy = false;
        }
    }

    public void ToggleMicrophone()
    {
        if (!IsConnected)
            return;

        try
        {
            if (MicrophoneEnabled)
            {
                VivoxService.Instance.MuteInputDevice();
                MicrophoneEnabled = false;
            }
            else
            {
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
            Debug.LogError("[Vivox] Microphone: " + ex);
        }
    }

    public void ToggleOpponentMute()
    {
        if (!IsConnected)
            return;

        try
        {
            // TITUDO is currently a two-player game.
            // Muting local output silences the opponent.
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
            Debug.LogError("[Vivox] Speaker: " + ex);
        }
    }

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
            if (initialized)
            {
                VivoxService.Instance.MuteInputDevice();

                if (!string.IsNullOrEmpty(channel) &&
                    VivoxService.Instance.IsLoggedIn)
                {
                    await VivoxService.Instance
                        .LeaveChannelAsync(channel);
                }
            }
        }
        catch (Exception ex)
        {
            Debug.LogError("[Vivox] Leave: " + ex);
        }

        SetStatus("Voice disconnected");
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
