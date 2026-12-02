
using UnityEngine;

public class SettingsPanelController : MonoBehaviour
{
    [Header("Main Panel")]
    [SerializeField] private GameObject settingsPanel;

    [Header("Content Panels")]
    [SerializeField] private GameObject graphicsContent;
    [SerializeField] private GameObject audioContent;
    [SerializeField] private GameObject controlsContent;
    [SerializeField] private GameObject gameplayContent;
    [SerializeField] private GameObject accessibilityContent;

    private GameObject[] contentPanels;

    private void Awake()
    {
        contentPanels = new GameObject[]
        {
            graphicsContent,
            audioContent,
            controlsContent,
            gameplayContent,
            accessibilityContent
        };
    }

    private void Start()
    {
        // Only hide the main settings panel.
        // Do not disable the section buttons individually.
        if (settingsPanel != null)
            settingsPanel.SetActive(false);
    }

    public void OpenSettings()
    {
        if (settingsPanel == null)
        {
            Debug.LogError("Settings Panel is not assigned!");
            return;
        }

        settingsPanel.SetActive(true);

        ShowGraphics();

        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
    }

    public void CloseSettings()
    {
        if (settingsPanel != null)
            settingsPanel.SetActive(false);
    }

    private void ShowSection(GameObject selectedPanel)
    {
        if (selectedPanel == null)
        {
            Debug.LogError("Selected settings content panel is missing!");
            return;
        }

        foreach (GameObject panel in contentPanels)
        {
            if (panel != null)
                panel.SetActive(panel == selectedPanel);
        }
    }

    public void ShowGraphics()
    {
        ShowSection(graphicsContent);
    }

    public void ShowAudio()
    {
        ShowSection(audioContent);
    }

    public void ShowControls()
    {
        ShowSection(controlsContent);
    }

    public void ShowGameplay()
    {
        ShowSection(gameplayContent);
    }

    public void ShowAccessibility()
    {
        ShowSection(accessibilityContent);
    }
}
