
using UnityEngine;
using TMPro;
using System.Collections.Generic;

public class DisplayModeSettings : MonoBehaviour
{
    [Header("Display Mode Dropdown")]
    [SerializeField] private TMP_Dropdown displayModeDropdown;

    private const string SaveKey = "DisplayMode";

    private void Start()
    {
        if (displayModeDropdown == null)
        {
            Debug.LogError(
                "DisplayModeSettings: Dropdown is not assigned!"
            );
            return;
        }

        // Create the available display modes.
        displayModeDropdown.ClearOptions();

        displayModeDropdown.AddOptions(new List<string>
        {
            "Fullscreen",
            "Borderless",
            "Windowed"
        });

        // Load the saved display mode.
        int savedMode = PlayerPrefs.GetInt(SaveKey, 0);
        savedMode = Mathf.Clamp(savedMode, 0, 2);

        // Update the dropdown without triggering the event.
        displayModeDropdown.SetValueWithoutNotify(savedMode);
        displayModeDropdown.RefreshShownValue();

        // Register the dropdown event.
        displayModeDropdown.onValueChanged.AddListener(
            ChangeDisplayMode
        );

        // Apply the saved display mode.
        ApplyDisplayMode(savedMode);
    }

    public void ChangeDisplayMode(int mode)
    {
        if (mode < 0 || mode > 2)
            return;

        ApplyDisplayMode(mode);

        // Save the player's selection.
        PlayerPrefs.SetInt(SaveKey, mode);
        PlayerPrefs.Save();
    }

    private void ApplyDisplayMode(int mode)
    {
        FullScreenMode selectedMode;

        switch (mode)
        {
            case 0:
                selectedMode = FullScreenMode.ExclusiveFullScreen;
                break;

            case 1:
                selectedMode = FullScreenMode.FullScreenWindow;
                break;

            case 2:
                selectedMode = FullScreenMode.Windowed;
                break;

            default:
                return;
        }

        // Request the selected display mode.
        Screen.fullScreenMode = selectedMode;

        Debug.Log(
            "[Display Settings] Selected: " +
            displayModeDropdown.options[mode].text +
            " | Requested: " + selectedMode +
            " | Current: " + Screen.fullScreenMode
        );
    }

    private void OnDestroy()
    {
        if (displayModeDropdown != null)
        {
            displayModeDropdown.onValueChanged.RemoveListener(
                ChangeDisplayMode
            );
        }
    }
}
