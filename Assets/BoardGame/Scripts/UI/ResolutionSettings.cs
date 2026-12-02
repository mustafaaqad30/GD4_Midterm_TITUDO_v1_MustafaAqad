
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class ResolutionSettings : MonoBehaviour
{
    [Header("Resolution Dropdown")]
    [SerializeField] private TMP_Dropdown resolutionDropdown;

    private readonly List<Resolution> availableResolutions =
        new List<Resolution>();

    private const string WidthKey = "ResolutionWidth";
    private const string HeightKey = "ResolutionHeight";

    private void Start()
    {
        if (resolutionDropdown == null)
        {
            Debug.LogError(
                "ResolutionSettings: Dropdown is not assigned!"
            );
            return;
        }

        resolutionDropdown.onValueChanged.RemoveListener(
            ChangeResolution
        );

        availableResolutions.Clear();

        List<string> options = new List<string>();

        foreach (Resolution resolution in Screen.resolutions)
        {
            // Show each width/height combination once.
            bool exists = availableResolutions.Exists(
                r => r.width == resolution.width &&
                     r.height == resolution.height
            );

            if (exists)
                continue;

            availableResolutions.Add(resolution);

            options.Add(
                resolution.width + " x " + resolution.height
            );
        }

        // Fallback for environments with no reported resolutions.
        if (availableResolutions.Count == 0)
        {
            availableResolutions.Add(Screen.currentResolution);

            options.Add(
                Screen.currentResolution.width + " x " +
                Screen.currentResolution.height
            );
        }

        resolutionDropdown.ClearOptions();
        resolutionDropdown.AddOptions(options);

        int savedWidth = PlayerPrefs.GetInt(
            WidthKey, Screen.width
        );

        int savedHeight = PlayerPrefs.GetInt(
            HeightKey, Screen.height
        );

        int selectedIndex = 0;

        for (int i = 0; i < availableResolutions.Count; i++)
        {
            Resolution resolution = availableResolutions[i];

            if (resolution.width == savedWidth &&
                resolution.height == savedHeight)
            {
                selectedIndex = i;
                break;
            }
        }

        resolutionDropdown.SetValueWithoutNotify(selectedIndex);
        resolutionDropdown.RefreshShownValue();

        resolutionDropdown.onValueChanged.AddListener(
            ChangeResolution
        );

        // Apply only a previously saved resolution.
        if (PlayerPrefs.HasKey(WidthKey) &&
            PlayerPrefs.HasKey(HeightKey))
        {
            ApplyResolution(selectedIndex);
        }
    }

    public void ChangeResolution(int index)
    {
        if (index < 0 || index >= availableResolutions.Count)
            return;

        Resolution resolution = availableResolutions[index];

        PlayerPrefs.SetInt(WidthKey, resolution.width);
        PlayerPrefs.SetInt(HeightKey, resolution.height);
        PlayerPrefs.Save();

        ApplyResolution(index);
    }

    private void ApplyResolution(int index)
    {
        Resolution resolution = availableResolutions[index];

        // Preserve the display mode selected by the player.
        Screen.SetResolution(
            resolution.width,
            resolution.height,
            Screen.fullScreenMode
        );

        Debug.Log(
            "[Resolution Settings] Selected: " +
            resolution.width + "x" + resolution.height +
            " | Current: " + Screen.width + "x" + Screen.height
        );
    }

    private void OnDestroy()
    {
        if (resolutionDropdown != null)
        {
            resolutionDropdown.onValueChanged.RemoveListener(
                ChangeResolution
            );
        }
    }
}
