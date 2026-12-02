
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;

public class OnlinePlayerCamera : MonoBehaviour
{
    [Header("Camera")]
    [SerializeField] private Camera playerCamera;

    [Header("Look Settings")]
    [SerializeField] private float mouseSensitivity = 0.03f;
    [SerializeField] private float lookSmoothness = 10f;

    [Header("Rotation Limits")]
    [SerializeField] private float maxLookAngle = 70f;
    [SerializeField] private float maxHorizontalAngle = 60f;

    [Header("UI")]
    [SerializeField] private GameObject skillShopPanel;

    private float targetPitch;
    private float targetYaw;

    private float smoothPitch;
    private float smoothYaw;

    private float cameraBaseYaw;
    private float playerBaseYaw;

    private bool isLocalPlayerCamera = false;
    private bool setupComplete = false;
    private bool externalCameraLock = false;

    private void Start()
    {
        playerBaseYaw = transform.eulerAngles.y;

        if (playerCamera != null)
        {
            cameraBaseYaw =
                playerCamera.transform.localEulerAngles.y;

            playerCamera.enabled = false;

            AudioListener listener =
                playerCamera.GetComponent<AudioListener>();

            if (listener != null)
                listener.enabled = false;
        }

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private void Update()
    {
        if (!setupComplete)
        {
            TrySetupCamera();
            return;
        }

        if (!isLocalPlayerCamera || playerCamera == null)
            return;

        if (BoardGameManager.Instance == null)
            return;

        if (!BoardGameManager.Instance.TargetSelected.Value)
            return;

        if (skillShopPanel != null &&
            skillShopPanel.activeInHierarchy)
        {
            return;
        }

        if (externalCameraLock)
            return;

        if (Mouse.current == null)
            return;

        if (EventSystem.current != null &&
            EventSystem.current.IsPointerOverGameObject())
        {
            return;
        }

        Vector2 mouseDelta =
            Mouse.current.delta.ReadValue();

        // Mouse Sensitivity.

        float currentSensitivity =
            mouseSensitivity *
            MouseSensitivitySettings.SensitivityMultiplier;

        // Invert Mouse X.

        float horizontalDirection =
            InvertMouseXSettings.Direction;

        // Invert Mouse Y.

        float verticalDirection =
            InvertMouseYSettings.Direction;

        // Horizontal movement.

        float yawOffset =
            Mathf.DeltaAngle(playerBaseYaw, targetYaw);

        yawOffset +=
            mouseDelta.x *
            currentSensitivity *
            horizontalDirection;

        yawOffset = Mathf.Clamp(
            yawOffset,
            -maxHorizontalAngle,
            maxHorizontalAngle
        );

        targetYaw = playerBaseYaw + yawOffset;

        // Vertical movement.

        targetPitch -=
            mouseDelta.y *
            currentSensitivity *
            verticalDirection;

        targetPitch = Mathf.Clamp(
            targetPitch,
            -maxLookAngle,
            maxLookAngle
        );

        // Camera Smoothing Settings.

        if (CameraSmoothingSettings.IsEnabled)
        {
            float smoothing =
                1f - Mathf.Exp(
                    -lookSmoothness * Time.deltaTime
                );

            smoothYaw = Mathf.LerpAngle(
                smoothYaw,
                targetYaw,
                smoothing
            );

            smoothPitch = Mathf.LerpAngle(
                smoothPitch,
                targetPitch,
                smoothing
            );
        }
        else
        {
            // Immediate camera movement.

            smoothYaw = targetYaw;
            smoothPitch = targetPitch;
        }

        // Apply camera rotation.

        transform.rotation = Quaternion.Euler(
            0f,
            smoothYaw,
            0f
        );

        playerCamera.transform.localRotation =
            Quaternion.Euler(
                smoothPitch,
                cameraBaseYaw,
                0f
            );
    }

    private void TrySetupCamera()
    {
        if (BoardGameManager.Instance == null)
            return;

        int localPlayer =
            BoardGameManager.Instance.GetLocalPlayerNumber();

        if (localPlayer == -1)
            return;

        bool thisIsPlayer1 =
            gameObject.name == "Player1" ||
            gameObject.name == "Player 1";

        bool thisIsPlayer2 =
            gameObject.name == "Player2" ||
            gameObject.name == "Player 2";

        isLocalPlayerCamera =
            (localPlayer == 0 && thisIsPlayer1) ||
            (localPlayer == 1 && thisIsPlayer2);

        if (playerCamera != null)
        {
            playerCamera.enabled = isLocalPlayerCamera;

            AudioListener listener =
                playerCamera.GetComponent<AudioListener>();

            if (listener != null)
                listener.enabled = isLocalPlayerCamera;
        }

        setupComplete = true;

        if (!isLocalPlayerCamera || playerCamera == null)
            return;

        playerBaseYaw = transform.eulerAngles.y;

        targetYaw = playerBaseYaw;
        smoothYaw = targetYaw;

        float cameraX =
            playerCamera.transform.localEulerAngles.x;

        if (cameraX > 180f)
            cameraX -= 360f;

        targetPitch = Mathf.Clamp(
            cameraX,
            -maxLookAngle,
            maxLookAngle
        );

        smoothPitch = targetPitch;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        Debug.Log(
            "Local camera activated for Player " +
            (localPlayer + 1)
        );
    }

    public void SetCameraLocked(bool locked)
    {
        externalCameraLock = locked;
    }

    public void ResetCameraView()
    {
        targetYaw = playerBaseYaw;
        smoothYaw = playerBaseYaw;

        targetPitch = 0f;
        smoothPitch = 0f;

        transform.rotation = Quaternion.Euler(
            0f,
            playerBaseYaw,
            0f
        );

        if (playerCamera != null)
        {
            playerCamera.transform.localRotation =
                Quaternion.Euler(
                    0f,
                    cameraBaseYaw,
                    0f
                );
        }
    }
}
