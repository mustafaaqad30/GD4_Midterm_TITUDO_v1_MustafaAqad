
using UnityEngine;
using TMPro;

public class CopyRoomCodeButton : MonoBehaviour
{
    [SerializeField] private TMP_Text roomCodeText;
    [SerializeField] private TMP_Text buttonText;

    public void CopyCode()
    {
        if (roomCodeText == null)
        {
            Debug.LogWarning("Room Code Text is not assigned!");
            return;
        }

        string code = roomCodeText.text.Trim();

        // Remove "Room Code:" and keep only the actual code.
        int colonIndex = code.IndexOf(':');

        if (colonIndex >= 0)
            code = code.Substring(colonIndex + 1).Trim();

        if (string.IsNullOrWhiteSpace(code) || code == "-----")
        {
            Debug.LogWarning("No valid room code to copy.");
            return;
        }

        GUIUtility.systemCopyBuffer = code;

        if (buttonText != null)
            buttonText.text = "Copied!";

        Debug.Log("Copied room code: " + code);
    }
}
