
using UnityEngine;
using UnityEngine.UI;

public class CameraSmoothingSettings : MonoBehaviour
{
    [SerializeField] private Toggle cameraSmoothingToggle;

    public const string SaveKey = "CameraSmoothing";

    public static bool IsEnabled =>
        PlayerPrefs.GetInt(SaveKey, 1) == 1;

    private void Start()
    {
        if (cameraSmoothingToggle == null)
            return;

        cameraSmoothingToggle.SetIsOnWithoutNotify(
            IsEnabled);

        cameraSmoothingToggle.onValueChanged.AddListener(
            ChangeCameraSmoothing);
    }

    public void ChangeCameraSmoothing(bool value)
    {
        PlayerPrefs.SetInt(
            SaveKey, value ? 1 : 0);

        PlayerPrefs.Save();

        Debug.Log(
            "[Controls] Camera Smoothing: " +
            (value ? "On" : "Off"));
    }

    private void OnDestroy()
    {
        if (cameraSmoothingToggle != null)
        {
            cameraSmoothingToggle.onValueChanged
                .RemoveListener(ChangeCameraSmoothing);
        }
    }
}
