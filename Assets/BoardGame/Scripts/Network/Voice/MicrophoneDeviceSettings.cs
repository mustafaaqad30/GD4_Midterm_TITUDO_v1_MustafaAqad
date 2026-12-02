
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Unity.Services.Vivox;
using TMPro;

public class MicrophoneDeviceSettings : MonoBehaviour
{
    [SerializeField]
    private TMP_Dropdown microphoneDeviceDropdown;

    private List<VivoxInputDevice> devices =
        new List<VivoxInputDevice>();

    private bool ready;
    private bool changingDevice;
    private bool subscribed;

    // =====================================
    // INITIALIZATION
    // =====================================

    private async void Start()
    {
        if (microphoneDeviceDropdown == null)
        {
            Debug.LogWarning(
                "[Microphone Device] Dropdown missing.");

            return;
        }

        microphoneDeviceDropdown.interactable = false;

        ShowPlaceholder("Loading devices...");

        try
        {
            await GameVoiceChat
                .EnsureVivoxInitializedAsync();

            if (this == null)
                return;

            VivoxService.Instance
                .AvailableInputDevicesChanged +=
                    RefreshDeviceList;

            subscribed = true;

            microphoneDeviceDropdown.onValueChanged
                .AddListener(ChangeMicrophoneDevice);

            ready = true;

            RefreshDeviceList();
        }
        catch (Exception ex)
        {
            if (this == null)
                return;

            ready = false;

            ShowPlaceholder("Devices unavailable");

            Debug.LogError(
                "[Microphone Device] " + ex);
        }
    }

    private void Update()
    {
        if (microphoneDeviceDropdown == null)
            return;

        microphoneDeviceDropdown.interactable =
            ready &&
            !changingDevice &&
            devices.Count > 0 &&
            GameVoiceChat.VoiceChatEnabled;
    }

    // =====================================
    // REFRESH DEVICE LIST
    // =====================================

    private void RefreshDeviceList()
    {
        if (microphoneDeviceDropdown == null)
            return;

        devices = VivoxService.Instance
            .AvailableInputDevices
            .Where(device =>
                device.DeviceName != "No Device")
            .ToList();

        microphoneDeviceDropdown.Hide();

        microphoneDeviceDropdown.ClearOptions();

        if (devices.Count == 0)
        {
            ShowPlaceholder("No microphones found");

            return;
        }

        List<string> options = devices
            .Select(device =>
                device.DeviceName == "Default System Device"
                    ? "Default Microphone"
                    : device.DeviceName)
            .ToList();

        microphoneDeviceDropdown.AddOptions(options);

        VivoxInputDevice savedDevice =
            GameVoiceChat.GetSavedMicrophoneDevice();

        int selectedIndex = savedDevice == null
            ? -1
            : devices.FindIndex(
                device =>
                    device.DeviceID ==
                    savedDevice.DeviceID);

        if (selectedIndex < 0)
        {
            var activeDevice =
                VivoxService.Instance.ActiveInputDevice;

            if (activeDevice != null)
            {
                selectedIndex = devices.FindIndex(
                    device =>
                        device.DeviceID ==
                        activeDevice.DeviceID);
            }
        }

        microphoneDeviceDropdown.SetValueWithoutNotify(
            Mathf.Max(0, selectedIndex));

        microphoneDeviceDropdown.RefreshShownValue();
    }

    // =====================================
    // CHANGE MICROPHONE
    // =====================================

    public async void ChangeMicrophoneDevice(int index)
    {
        if (!ready ||
            changingDevice ||
            !GameVoiceChat.VoiceChatEnabled ||
            index < 0 ||
            index >= devices.Count)
        {
            return;
        }

        changingDevice = true;

        VivoxInputDevice selectedDevice = devices[index];

        try
        {
            if (GameVoiceChat.Instance != null)
            {
                await GameVoiceChat.Instance
                    .SetMicrophoneDeviceAsync(
                        selectedDevice.DeviceID);
            }
            else
            {
                PlayerPrefs.SetString(
                    GameVoiceChat.MicrophoneDeviceKey,
                    selectedDevice.DeviceID);

                PlayerPrefs.Save();
            }

            Debug.Log(
                "[Microphone Settings] Selected: " +
                selectedDevice.DeviceName);
        }
        catch (Exception ex)
        {
            Debug.LogError(
                "[Microphone Settings] " + ex);
        }
        finally
        {
            if (this != null)
            {
                changingDevice = false;

                RefreshDeviceList();
            }
        }
    }

    // =====================================
    // PLACEHOLDER
    // =====================================

    private void ShowPlaceholder(string message)
    {
        microphoneDeviceDropdown.ClearOptions();

        microphoneDeviceDropdown.AddOptions(
            new List<string> { message });

        microphoneDeviceDropdown.SetValueWithoutNotify(0);

        microphoneDeviceDropdown.RefreshShownValue();

        microphoneDeviceDropdown.interactable = false;
    }

    // =====================================
    // CLEANUP
    // =====================================

    private void OnDestroy()
    {
        if (microphoneDeviceDropdown != null)
        {
            microphoneDeviceDropdown.onValueChanged
                .RemoveListener(ChangeMicrophoneDevice);
        }

        if (subscribed)
        {
            VivoxService.Instance
                .AvailableInputDevicesChanged -=
                    RefreshDeviceList;
        }
    }
}
