
using System;
using System.Threading.Tasks;
using TMPro;
using Unity.Services.Authentication;
using Unity.Services.Authentication.PlayerAccounts;
using Unity.Services.Core;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class PlayerLoginManager : MonoBehaviour
{
    public static PlayerLoginManager Instance { get; private set; }

    [Header("Panels")]
    [SerializeField] private GameObject loginPanel;
    [SerializeField] private GameObject namePanel;
    [SerializeField] private GameObject mainMenuPanel;

    [Header("Login")]
    [SerializeField] private TMP_Text loginStatusText;
    [SerializeField] private Button unityLoginButton;
    [SerializeField] private Button guestLoginButton;

    [Header("Name")]
    [SerializeField] private TMP_InputField nameInput;
    [SerializeField] private TMP_Text nameStatusText;
    [SerializeField] private Button doneButton;
    [SerializeField] private Button randomNameButton;

    [Header("Tutorial")]
    [SerializeField] private string tutorialSceneName = "Tutorial";

    public string PlayerName { get; private set; } = "";

    public string PlayerId =>
        AuthenticationService.Instance.PlayerId;

    private bool busy;
    private bool initialized;
    private bool loginCompleted;

    private void Awake()
    {
        Instance = this;
    }

    private async void Start()
    {
        PlayerSession.Clear();

        ShowOnly(loginPanel);
        SetLoginStatus("Initializing...");

        if (unityLoginButton != null)
        {
            unityLoginButton.interactable = false;
            unityLoginButton.onClick.AddListener(
                OnUnityLoginClicked);
        }

        if (guestLoginButton != null)
        {
            guestLoginButton.interactable = false;
            guestLoginButton.onClick.AddListener(
                OnGuestLoginClicked);
        }

        if (doneButton != null)
        {
            doneButton.onClick.AddListener(
                OnDoneClicked);
        }

        if (randomNameButton != null)
        {
            randomNameButton.onClick.AddListener(
                GenerateRandomName);
        }

        try
        {
            if (UnityServices.State !=
                ServicesInitializationState.Initialized)
            {
                await UnityServices.InitializeAsync();
            }

            PlayerAccountService.Instance.SignedIn +=
                OnUnityAccountSignedIn;

            initialized = true;

            if (AuthenticationService.Instance.IsSignedIn)
            {
                await CheckPlayerNameAsync();
            }
            else if (
                AuthenticationService.Instance.SessionTokenExists)
            {
                await RestoreSessionAsync();
            }
            else
            {
                ShowLogin();
            }
        }
        catch (Exception e)
        {
            ShowLoginError(e);
        }
    }

    // =====================================
    // RESTORE SESSION
    // =====================================

    private async Task RestoreSessionAsync()
    {
        try
        {
            SetLoginStatus("Restoring session...");

            await AuthenticationService.Instance
                .SignInAnonymouslyAsync();

            await CheckPlayerNameAsync();
        }
        catch (Exception e)
        {
            Debug.LogWarning(
                "[Login] Session restore failed: " +
                e.Message);

            ShowLogin();
        }
    }

    // =====================================
    // GUEST LOGIN
    // =====================================

    private void OnGuestLoginClicked()
    {
        _ = LoginAsGuestAsync();
    }

    private async Task LoginAsGuestAsync()
    {
        if (!initialized || busy)
            return;

        busy = true;
        SetLoginButtons(false);

        SetLoginStatus("Signing in as guest...");

        try
        {
            if (!AuthenticationService.Instance.IsSignedIn)
            {
                await AuthenticationService.Instance
                    .SignInAnonymouslyAsync();
            }

            await CheckPlayerNameAsync();
        }
        catch (Exception e)
        {
            ShowLoginError(e);
        }
        finally
        {
            busy = false;
            SetLoginButtons(initialized);
        }
    }

    // =====================================
    // UNITY LOGIN
    // =====================================

    private void OnUnityLoginClicked()
    {
        _ = LoginWithUnityAsync();
    }

    private async Task LoginWithUnityAsync()
    {
        if (!initialized || busy)
            return;

        busy = true;
        SetLoginButtons(false);

        SetLoginStatus("Opening Unity login...");

        try
        {
            if (PlayerAccountService.Instance.IsSignedIn)
            {
                await CompleteUnitySignInAsync();
            }
            else
            {
                await PlayerAccountService.Instance
                    .StartSignInAsync();

                SetLoginStatus(
                    "Complete sign-in in your browser...");
            }
        }
        catch (Exception e)
        {
            ShowLoginError(e);
        }
        finally
        {
            busy = false;
            SetLoginButtons(initialized);
        }
    }

    private async void OnUnityAccountSignedIn()
    {
        await CompleteUnitySignInAsync();
    }

    private async Task CompleteUnitySignInAsync()
    {
        if (loginCompleted)
            return;

        try
        {
            SetLoginStatus("Signing in...");

            if (AuthenticationService.Instance.IsSignedIn)
            {
                AuthenticationService.Instance.SignOut();
            }

            await AuthenticationService.Instance
                .SignInWithUnityAsync(
                    PlayerAccountService.Instance.AccessToken);

            loginCompleted = true;

            await CheckPlayerNameAsync();
        }
        catch (Exception e)
        {
            loginCompleted = false;
            ShowLoginError(e);
        }
        finally
        {
            busy = false;
            SetLoginButtons(initialized);
        }
    }

    // =====================================
    // PLAYER NAME
    // =====================================

    private async Task CheckPlayerNameAsync()
    {
        try
        {
            string savedName =
                await AuthenticationService.Instance
                    .GetPlayerNameAsync(false);

            if (string.IsNullOrWhiteSpace(savedName))
            {
                PlayerName = "";

                ShowOnly(namePanel);

                if (nameStatusText != null)
                    nameStatusText.text =
                        "Choose your player name";
            }
            else
            {
                PlayerName = savedName;
                CompleteLogin();
            }
        }
        catch (Exception e)
        {
            Debug.LogException(e);
            ShowLoginError(e);
        }
    }

    private void OnDoneClicked()
    {
        _ = SaveNameAsync();
    }

    private async Task SaveNameAsync()
    {
        if (busy || nameInput == null)
            return;

        string requestedName = nameInput.text.Trim();

        if (requestedName.Length < 3 ||
            requestedName.Length > 16 ||
            requestedName.Contains(" "))
        {
            if (nameStatusText != null)
                nameStatusText.text =
                    "Use 3-16 characters without spaces.";

            return;
        }

        busy = true;

        if (doneButton != null)
            doneButton.interactable = false;

        if (nameStatusText != null)
            nameStatusText.text = "Saving name...";

        try
        {
            PlayerName =
                await AuthenticationService.Instance
                    .UpdatePlayerNameAsync(requestedName);

            CompleteLogin();
        }
        catch (Exception e)
        {
            Debug.LogException(e);

            if (nameStatusText != null)
                nameStatusText.text =
                    "Could not save name. Try again.";
        }
        finally
        {
            busy = false;

            if (doneButton != null)
                doneButton.interactable = true;
        }
    }

    private void GenerateRandomName()
    {
        if (nameInput == null)
            return;

        string[] first =
        {
            "Dark", "Shadow", "Iron",
            "Silent", "Last"
        };

        string[] second =
        {
            "Hand", "King", "Ace",
            "Wolf", "Ghost"
        };

        nameInput.text =
            first[UnityEngine.Random.Range(0, first.Length)] +
            second[UnityEngine.Random.Range(0, second.Length)] +
            UnityEngine.Random.Range(10, 99);
    }

    // =====================================
    // LOGIN COMPLETE + TUTORIAL
    // =====================================

    private void CompleteLogin()
    {
        PlayerSession.SetPlayer(
            PlayerName,
            AuthenticationService.Instance.PlayerId);

        string tutorialKey =
            GetTutorialKey();

        bool tutorialCompleted =
            PlayerPrefs.GetInt(tutorialKey, 0) == 1;

        if (!tutorialCompleted)
        {
            Debug.Log(
                "[Login] Starting tutorial for: " +
                PlayerName);

            SceneManager.LoadScene(tutorialSceneName);
        }
        else
        {
            OpenMainMenu();
        }
    }

    private string GetTutorialKey()
    {
        return "TITUDO_TutorialCompleted_" +
            AuthenticationService.Instance.PlayerId;
    }

    // Call this when the tutorial is completed.
    public static void MarkTutorialCompleted(string playerId)
    {
        if (string.IsNullOrWhiteSpace(playerId))
            return;

        string key =
            "TITUDO_TutorialCompleted_" + playerId;

        PlayerPrefs.SetInt(key, 1);
        PlayerPrefs.Save();

        Debug.Log(
            "[Tutorial] Completed for player: " +
            playerId);
    }

    private void OpenMainMenu()
    {
        ShowOnly(mainMenuPanel);

        Debug.Log("[Login] Welcome: " + PlayerName);
    }

    // =====================================
    // UI HELPERS
    // =====================================

    private void ShowLogin()
    {
        ShowOnly(loginPanel);

        SetLoginStatus(
            "Sign in with Unity or continue as guest.");

        SetLoginButtons(initialized);
    }

    private void ShowLoginError(Exception e)
    {
        Debug.LogException(e);

        ShowOnly(loginPanel);

        SetLoginStatus(
            "Login failed. Please try again.");

        SetLoginButtons(initialized);

        busy = false;
    }

    private void SetLoginButtons(bool interactable)
    {
        if (unityLoginButton != null)
            unityLoginButton.interactable = interactable;

        if (guestLoginButton != null)
            guestLoginButton.interactable = interactable;
    }

    private void SetLoginStatus(string message)
    {
        if (loginStatusText != null)
            loginStatusText.text = message;
    }

    private void ShowOnly(GameObject target)
    {
        if (loginPanel != null)
            loginPanel.SetActive(target == loginPanel);

        if (namePanel != null)
            namePanel.SetActive(target == namePanel);

        if (mainMenuPanel != null)
            mainMenuPanel.SetActive(target == mainMenuPanel);
    }

    private void OnDestroy()
    {
        if (initialized)
        {
            PlayerAccountService.Instance.SignedIn -=
                OnUnityAccountSignedIn;
        }

        if (unityLoginButton != null)
            unityLoginButton.onClick.RemoveListener(
                OnUnityLoginClicked);

        if (guestLoginButton != null)
            guestLoginButton.onClick.RemoveListener(
                OnGuestLoginClicked);

        if (doneButton != null)
            doneButton.onClick.RemoveListener(
                OnDoneClicked);

        if (randomNameButton != null)
            randomNameButton.onClick.RemoveListener(
                GenerateRandomName);

        if (Instance == this)
            Instance = null;
    }
}
