
using UnityEngine;
using TMPro;
using System.Collections.Generic;

public class VSyncSettings : MonoBehaviour
{
    [Header("VSync Dropdown")]
    [SerializeField] private TMP_Dropdown vSyncDropdown;

    private const string SaveKey = "VSync";

    private void Start()
    {
        if (vSyncDropdown == null)
        {
            Debug.LogError("VSync Dropdown is not assigned!");
            return;
        }

        vSyncDropdown.ClearOptions();

        vSyncDropdown.AddOptions(new List<string>
        {
            "Off",
            "On"
        });

        int savedValue = PlayerPrefs.GetInt(SaveKey, 0);
        savedValue = Mathf.Clamp(savedValue, 0, 1);

        vSyncDropdown.SetValueWithoutNotify(savedValue);
        vSyncDropdown.RefreshShownValue();

        vSyncDropdown.onValueChanged.AddListener(ChangeVSync);

        ApplyVSync(savedValue);
    }

    public void ChangeVSync(int value)
    {
        value = Mathf.Clamp(value, 0, 1);

        ApplyVSync(value);

        PlayerPrefs.SetInt(SaveKey, value);
        PlayerPrefs.Save();
    }

    private void ApplyVSync(int value)
    {
        QualitySettings.vSyncCount = value;

        Debug.Log(
            "[VSync Settings] Selected: " +
            (value == 1 ? "On" : "Off") +
            " | Current: " + QualitySettings.vSyncCount
        );
    }

    private void OnDestroy()
    {
        if (vSyncDropdown != null)
        {
            vSyncDropdown.onValueChanged.RemoveListener(
                ChangeVSync
            );
        }
    }
}
