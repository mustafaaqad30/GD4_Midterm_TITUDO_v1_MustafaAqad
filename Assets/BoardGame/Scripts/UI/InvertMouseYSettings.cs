
using UnityEngine;
using UnityEngine.UI;

public class InvertMouseYSettings : MonoBehaviour
{
    [SerializeField] private Toggle invertMouseYToggle;

    public const string SaveKey = "InvertMouseY";

    public static bool IsInverted =>
        PlayerPrefs.GetInt(SaveKey, 0) == 1;

    public static float Direction =>
        IsInverted ? -1f : 1f;

    private void Start()
    {
        if (invertMouseYToggle == null)
            return;

        invertMouseYToggle.SetIsOnWithoutNotify(
            IsInverted);

        invertMouseYToggle.onValueChanged.AddListener(
            ChangeInvertMouseY);
    }

    public void ChangeInvertMouseY(bool value)
    {
        PlayerPrefs.SetInt(
            SaveKey, value ? 1 : 0);

        PlayerPrefs.Save();

        Debug.Log(
            "[Controls] Invert Mouse Y: " +
            (value ? "On" : "Off"));
    }

    private void OnDestroy()
    {
        if (invertMouseYToggle != null)
        {
            invertMouseYToggle.onValueChanged
                .RemoveListener(ChangeInvertMouseY);
        }
    }
}
