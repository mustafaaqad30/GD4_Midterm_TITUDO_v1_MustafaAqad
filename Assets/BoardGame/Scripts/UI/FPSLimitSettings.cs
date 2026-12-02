
using UnityEngine;
using TMPro;
using System.Collections.Generic;

public class FPSLimitSettings : MonoBehaviour
{
    [Header("FPS Limit Dropdown")]
    [SerializeField] private TMP_Dropdown fpsLimitDropdown;

    private const string SaveKey = "FPSLimit";

    private readonly int[] fpsValues =
    {
        30,
        60,
        120,
        -1
    };

    private void Start()
    {
        if (fpsLimitDropdown == null)
        {
            Debug.LogError("FPS Limit Dropdown is not assigned!");
            return;
        }

        fpsLimitDropdown.ClearOptions();

        fpsLimitDropdown.AddOptions(new List<string>
        {
            "30 FPS",
            "60 FPS",
            "120 FPS",
            "Unlimited"
        });

        int savedIndex = PlayerPrefs.GetInt(SaveKey, 1);

        savedIndex = Mathf.Clamp(
            savedIndex, 0, fpsValues.Length - 1
        );

        fpsLimitDropdown.SetValueWithoutNotify(savedIndex);
        fpsLimitDropdown.RefreshShownValue();

        fpsLimitDropdown.onValueChanged.AddListener(
            ChangeFPSLimit
        );

        ApplyFPSLimit(savedIndex);
    }

    public void ChangeFPSLimit(int index)
    {
        if (index < 0 || index >= fpsValues.Length)
            return;

        ApplyFPSLimit(index);

        PlayerPrefs.SetInt(SaveKey, index);
        PlayerPrefs.Save();
    }

    private void ApplyFPSLimit(int index)
    {
        Application.targetFrameRate = fpsValues[index];

        Debug.Log(
            "[FPS Limit] Selected: " +
            fpsLimitDropdown.options[index].text +
            " | Target: " + Application.targetFrameRate
        );

        if (QualitySettings.vSyncCount > 0)
        {
            Debug.Log(
                "[FPS Limit] VSync is enabled and overrides the FPS limit."
            );
        }
    }

    private void OnDestroy()
    {
        if (fpsLimitDropdown != null)
        {
            fpsLimitDropdown.onValueChanged.RemoveListener(
                ChangeFPSLimit
            );
        }
    }
}
