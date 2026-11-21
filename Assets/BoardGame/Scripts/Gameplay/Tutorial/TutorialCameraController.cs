
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;

public class TutorialCameraController : MonoBehaviour
{
    [SerializeField] private Camera playerCamera;

    [Header("Camera Movement")]
    [SerializeField] private float sensitivity = 0.03f;
    [SerializeField] private float smoothness = 10f;
    [SerializeField] private float maxHorizontalAngle = 60f;
    [SerializeField] private float maxVerticalAngle = 70f;

    private float baseYaw;
    private float baseCameraYaw;
    private float yawOffset;
    private float pitch;
    private float smoothYaw;
    private float smoothPitch;

    private void Start()
    {
        baseYaw = transform.eulerAngles.y;

        if (playerCamera != null)
        {
            playerCamera.enabled = true;

            AudioListener listener =
                playerCamera.GetComponent<AudioListener>();

            if (listener != null)
                listener.enabled = true;

            baseCameraYaw = playerCamera.transform.localEulerAngles.y;
        }

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private void Update()
    {
        if (playerCamera == null || Mouse.current == null)
            return;

        if (EventSystem.current != null &&
            EventSystem.current.IsPointerOverGameObject())
            return;

        Vector2 delta = Mouse.current.delta.ReadValue();

        yawOffset += delta.x * sensitivity;
        yawOffset = Mathf.Clamp(
            yawOffset,
            -maxHorizontalAngle,
            maxHorizontalAngle
        );

        pitch -= delta.y * sensitivity;
        pitch = Mathf.Clamp(
            pitch,
            -maxVerticalAngle,
            maxVerticalAngle
        );

        float smoothing =
            1f - Mathf.Exp(-smoothness * Time.deltaTime);

        smoothYaw = Mathf.LerpAngle(
            smoothYaw,
            baseYaw + yawOffset,
            smoothing
        );

        smoothPitch = Mathf.Lerp(
            smoothPitch,
            pitch,
            smoothing
        );

        transform.rotation =
            Quaternion.Euler(0f, smoothYaw, 0f);

        playerCamera.transform.localRotation =
            Quaternion.Euler(
                smoothPitch,
                baseCameraYaw,
                0f
            );
    }
}
