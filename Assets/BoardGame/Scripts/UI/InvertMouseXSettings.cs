
using UnityEngine;
using UnityEngine.UI;

public class InvertMouseXSettings : MonoBehaviour
{
    [SerializeField] private Toggle invertMouseXToggle;

    public const string SaveKey = "InvertMouseX";

    public static bool IsInverted =>
        PlayerPrefs.GetInt(SaveKey, 0) == 1;

    public static float Direction =>
        IsInverted ? -1f : 1f;

    private void Start()
    {
        if (invertMouseXToggle == null)
            return;

        invertMouseXToggle.SetIsOnWithoutNotify(
            IsInverted);

        invertMouseXToggle.onValueChanged.AddListener(
            ChangeInvertMouseX);
    }

    public void ChangeInvertMouseX(bool value)
    {
        PlayerPrefs.SetInt(
            SaveKey, value ? 1 : 0);

        PlayerPrefs.Save();

        Debug.Log(
            "[Controls] Invert Mouse X: " +
            (value ? "On" : "Off"));
    }

    private void OnDestroy()
    {
        if (invertMouseXToggle != null)
        {
            invertMouseXToggle.onValueChanged
                .RemoveListener(ChangeInvertMouseX);
        }
    }
}
