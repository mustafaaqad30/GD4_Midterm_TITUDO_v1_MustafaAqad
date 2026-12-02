
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

[DefaultExecutionOrder(-100)]
public class GraphicsSettingsManager : MonoBehaviour
{
    public static GraphicsSettingsManager Instance
    {
        get;
        private set;
    }

    private Volume brightnessVolume;
    private ColorAdjustments colorAdjustments;
    private VolumeProfile runtimeProfile;

    private int lastQualityLevel;

    private readonly int[] fpsValues =
    {
        30, 60, 120, -1
    };

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        DontDestroyOnLoad(gameObject);

        CreateBrightnessVolume();
        ApplyAllSettings();

        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void CreateBrightnessVolume()
    {
        GameObject volumeObject =
            new GameObject("GlobalBrightnessVolume");

        volumeObject.transform.SetParent(transform);

        brightnessVolume =
            volumeObject.AddComponent<Volume>();

        brightnessVolume.isGlobal = true;
        brightnessVolume.priority = 1000f;
        brightnessVolume.weight = 1f;

        runtimeProfile =
            ScriptableObject.CreateInstance<VolumeProfile>();

        brightnessVolume.sharedProfile = runtimeProfile;

        colorAdjustments =
            runtimeProfile.Add<ColorAdjustments>(false);

        colorAdjustments.active = true;
        colorAdjustments.postExposure.overrideState = true;
    }

    public void ApplyAllSettings()
    {
        ApplyGraphicsQuality();
        ApplyDisplaySettings();
        ApplyVSync();
        ApplyFPSLimit();
        ApplyBrightness();
    }

    public void ApplyGraphicsQuality()
    {
        int quality = PlayerPrefs.GetInt(
            "GraphicsQuality",
            QualitySettings.GetQualityLevel()
        );

        quality = Mathf.Clamp(
            quality,
            0,
            QualitySettings.names.Length - 1
        );

        QualitySettings.SetQualityLevel(quality, true);

        lastQualityLevel =
            QualitySettings.GetQualityLevel();

        ApplyVSync();
        ApplyFPSLimit();
    }

    public void ApplyDisplaySettings()
    {
        int mode = PlayerPrefs.GetInt("DisplayMode", 0);

        FullScreenMode displayMode;

        switch (mode)
        {
            case 1:
                displayMode =
                    FullScreenMode.FullScreenWindow;
                break;

            case 2:
                displayMode =
                    FullScreenMode.Windowed;
                break;

            default:
                displayMode =
                    FullScreenMode.ExclusiveFullScreen;
                break;
        }

        int width = PlayerPrefs.GetInt(
            "ResolutionWidth", Screen.width
        );

        int height = PlayerPrefs.GetInt(
            "ResolutionHeight", Screen.height
        );

        bool supported = false;

        foreach (Resolution resolution in Screen.resolutions)
        {
            if (resolution.width == width &&
                resolution.height == height)
            {
                supported = true;
                break;
            }
        }

        if (!supported)
        {
            width = Screen.currentResolution.width;
            height = Screen.currentResolution.height;
        }

        Screen.SetResolution(
            width,
            height,
            displayMode
        );
    }

    public void ApplyVSync()
    {
        QualitySettings.vSyncCount = Mathf.Clamp(
            PlayerPrefs.GetInt("VSync", 0),
            0,
            1
        );
    }

    public void ApplyFPSLimit()
    {
        int index = Mathf.Clamp(
            PlayerPrefs.GetInt("FPSLimit", 1),
            0,
            fpsValues.Length - 1
        );

        Application.targetFrameRate = fpsValues[index];
    }

    public void ApplyBrightness()
    {
        if (colorAdjustments == null)
            return;

        float brightness = Mathf.Clamp(
            PlayerPrefs.GetFloat("Brightness", 50f),
            0f,
            100f
        );

        colorAdjustments.postExposure.value =
            Mathf.Lerp(-1.5f, 1.5f, brightness / 100f);
    }

    private void LateUpdate()
    {
        int currentQuality =
            QualitySettings.GetQualityLevel();

        if (currentQuality != lastQualityLevel)
        {
            lastQualityLevel = currentQuality;

            ApplyVSync();
            ApplyFPSLimit();
        }

        ApplyBrightness();
    }

    private void OnSceneLoaded(
        Scene scene,
        LoadSceneMode mode)
    {
        ApplyVSync();
        ApplyFPSLimit();
        ApplyBrightness();

        Debug.Log(
            "[Graphics Manager] Settings active in: " +
            scene.name
        );
    }

    private void OnApplicationQuit()
    {
        PlayerPrefs.Save();
    }

    private void OnDestroy()
    {
        if (Instance != this)
            return;

        SceneManager.sceneLoaded -= OnSceneLoaded;

        if (runtimeProfile != null)
            Destroy(runtimeProfile);

        Instance = null;
    }
}
