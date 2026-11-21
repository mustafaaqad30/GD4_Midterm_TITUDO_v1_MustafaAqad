
using System;
using System.Threading.Tasks;
using UnityEngine;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Services.Core;
using Unity.Services.Authentication;
using Unity.Services.Relay;
using Unity.Services.Relay.Models;

public class RelayConnectionManager : MonoBehaviour
{
    public static RelayConnectionManager Instance { get; private set; }

    public string JoinCode { get; private set; } = "";
    public string Status { get; private set; } = "Not connected";

    public event Action<string> OnStatusChanged;
    public event Action<string> OnJoinCodeChanged;

    private NetworkManager networkManager;
    private UnityTransport transport;
    private GameVoiceChat voiceChat;

    private bool isBusy;
    private bool isLeaving;
    private bool callbacksRegistered;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogWarning("Duplicate RelayConnectionManager detected.");
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        voiceChat = GetComponent<GameVoiceChat>();

        if (voiceChat == null)
            voiceChat = gameObject.AddComponent<GameVoiceChat>();
    }

    private void Start()
    {
        InitializeNetworkReferences();
    }

    private bool InitializeNetworkReferences()
    {
        NetworkManager current = NetworkManager.Singleton;

        if (current == null)
        {
            SetStatus("NetworkManager not found.");
            return false;
        }

        if (networkManager != current)
        {
            UnregisterCallbacks();

            networkManager = current;
            transport = null;
        }

        transport = networkManager.NetworkConfig.NetworkTransport
            as UnityTransport;

        if (transport == null)
        {
            SetStatus("UnityTransport not found.");
            return false;
        }

        if (!callbacksRegistered)
        {
            networkManager.OnClientConnectedCallback += OnClientConnected;
            networkManager.OnClientDisconnectCallback += OnClientDisconnected;
            callbacksRegistered = true;
        }

        return true;
    }

    public async void CreateRoom()
    {
        await CreateRoomAsync();
    }

    public async void JoinRoom(string code)
    {
        await JoinRoomAsync(code);
    }

    private async Task InitializeServicesAsync()
    {
        if (UnityServices.State != ServicesInitializationState.Initialized)
        {
            await UnityServices.InitializeAsync();
        }

        if (!AuthenticationService.Instance.IsSignedIn)
        {
            await AuthenticationService.Instance.SignInAnonymouslyAsync();
        }
    }

    private bool CanStartConnection()
    {
        if (isBusy || isLeaving)
        {
            SetStatus("Please wait for the current operation.");
            return false;
        }

        if (!InitializeNetworkReferences())
            return false;

        if (networkManager.IsListening)
        {
            SetStatus("Already connected. Leave the room first.");
            return false;
        }

        if (networkManager.ShutdownInProgress)
        {
            SetStatus("Connection is shutting down. Please wait.");
            return false;
        }

        return true;
    }

    private async Task CreateRoomAsync()
    {
        if (!CanStartConnection())
            return;

        isBusy = true;
        SetStatus("Creating room...");

        try
        {
            await InitializeServicesAsync();

            Allocation allocation =
                await RelayService.Instance.CreateAllocationAsync(1);

            transport.SetRelayServerData(
                AllocationUtils.ToRelayServerData(allocation, "dtls"));

            string code =
                await RelayService.Instance.GetJoinCodeAsync(
                    allocation.AllocationId);

            if (!networkManager.StartHost())
            {
                SetStatus("Failed to start host.");
                return;
            }

            JoinCode = code;
            OnJoinCodeChanged?.Invoke(JoinCode);

            SetStatus("Room created. Code: " + JoinCode);
            Debug.Log("[Relay] HOST CREATED: " + JoinCode);

            StartVoice();
        }
        catch (Exception ex)
        {
            Debug.LogException(ex);
            SetStatus("Create room failed: " + ex.Message);
        }
        finally
        {
            isBusy = false;
        }
    }

    private async Task JoinRoomAsync(string code)
    {
        if (!CanStartConnection())
            return;

        code = (code ?? "").Trim().ToUpperInvariant();

        if (string.IsNullOrWhiteSpace(code))
        {
            SetStatus("Please enter a room code.");
            return;
        }

        isBusy = true;
        SetStatus("Joining room...");

        try
        {
            await InitializeServicesAsync();

            JoinAllocation allocation =
                await RelayService.Instance.JoinAllocationAsync(code);

            transport.SetRelayServerData(
                AllocationUtils.ToRelayServerData(allocation, "dtls"));

            if (!networkManager.StartClient())
            {
                SetStatus("Failed to start client.");
                return;
            }

            JoinCode = code;
            OnJoinCodeChanged?.Invoke(JoinCode);

            SetStatus("Connecting to room...");
        }
        catch (RelayServiceException ex)
        {
            Debug.LogWarning("[Relay] Join failed: " + ex.Message);

            // The service error is preserved in the Console
            // for accurate diagnosis.
            SetStatus("Unable to join room. Check the code and host connection.");
        }
        catch (Exception ex)
        {
            Debug.LogException(ex);
            SetStatus("Join room failed: " + ex.Message);
        }
        finally
        {
            isBusy = false;
        }
    }

    private void OnClientConnected(ulong clientId)
    {
        if (networkManager == null)
            return;

        if (networkManager.IsHost)
        {
            SetStatus(
                "Players connected: " +
                networkManager.ConnectedClients.Count + "/2");
        }
        else if (clientId == networkManager.LocalClientId)
        {
            SetStatus("Connected to room!");
            StartVoice();
        }
    }

    private void OnClientDisconnected(ulong clientId)
    {
        if (networkManager == null || isLeaving)
            return;

        if (networkManager.IsHost)
        {
            SetStatus(
                "Player disconnected. Players: " +
                networkManager.ConnectedClients.Count + "/2");
        }
        else if (clientId == networkManager.LocalClientId)
        {
            string reason = networkManager.DisconnectReason;

            LeaveVoice();
            ClearJoinCode();

            SetStatus(
                string.IsNullOrEmpty(reason)
                    ? "Disconnected from room."
                    : "Disconnected: " + reason);
        }
    }

    private void StartVoice()
    {
        if (voiceChat != null &&
            !string.IsNullOrEmpty(JoinCode))
        {
            voiceChat.JoinRoom(JoinCode);
        }
    }

    private void LeaveVoice()
    {
        if (voiceChat != null)
            voiceChat.LeaveRoom();
    }

    private void ClearJoinCode()
    {
        JoinCode = "";
        OnJoinCodeChanged?.Invoke("");
    }

    public async void LeaveRoom()
    {
        if (isLeaving || isBusy)
        {
            SetStatus("Please wait...");
            return;
        }

        isLeaving = true;
        SetStatus("Leaving room...");

        try
        {
            LeaveVoice();

            if (InitializeNetworkReferences())
            {
                if (networkManager.IsListening ||
                    networkManager.ShutdownInProgress)
                {
                    if (!networkManager.ShutdownInProgress)
                        networkManager.Shutdown();

                    float timeout = Time.realtimeSinceStartup + 10f;

                    while (networkManager != null &&
                           (networkManager.IsListening ||
                            networkManager.ShutdownInProgress))
                    {
                        if (Time.realtimeSinceStartup >= timeout)
                        {
                            SetStatus("Shutdown timed out. Restart may be required.");
                            return;
                        }

                        await Task.Yield();
                    }
                }
            }

            ClearJoinCode();
            SetStatus("Not connected");
        }
        catch (Exception ex)
        {
            Debug.LogException(ex);
            SetStatus("Leave room failed: " + ex.Message);
        }
        finally
        {
            isLeaving = false;
        }
    }

    private void SetStatus(string message)
    {
        Status = message;
        OnStatusChanged?.Invoke(message);
        Debug.Log("[Relay] " + message);
    }

    private void UnregisterCallbacks()
    {
        if (networkManager == null || !callbacksRegistered)
            return;

        networkManager.OnClientConnectedCallback -= OnClientConnected;
        networkManager.OnClientDisconnectCallback -= OnClientDisconnected;

        callbacksRegistered = false;
    }

    private void OnDestroy()
    {
        LeaveVoice();
        UnregisterCallbacks();

        if (Instance == this)
            Instance = null;
    }
}
