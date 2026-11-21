
using System;
using System.Collections;
using UnityEngine;

public class TutorialDestroyerCamera : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Camera playerCamera;
    [SerializeField] private Transform opponentSkillsHolder;
    [SerializeField] private MonoBehaviour tutorialLookController;

    [Header("Camera Position")]
    [SerializeField] private Vector3 cameraOffset =
        new Vector3(0.6f, 0.8f, -1.8f);

    [Header("Transition")]
    [SerializeField] private float transitionDuration = 0.8f;
    [SerializeField] private float revealDuration = 1f;

    private Vector3 originalPosition;
    private Quaternion originalRotation;

    private bool selecting;
    private bool busy;

    public bool IsSelecting => selecting;
    public bool CanSelectCard => selecting && !busy;

    public bool BeginSelection()
    {
        if (selecting || busy ||
            playerCamera == null ||
            opponentSkillsHolder == null)
        {
            Debug.LogWarning(
                "[Tutorial] Destroyer references missing.");
            return false;
        }

        originalPosition = playerCamera.transform.position;
        originalRotation = playerCamera.transform.rotation;

        selecting = true;
        busy = true;

        if (tutorialLookController != null)
            tutorialLookController.enabled = false;

        StartCoroutine(MoveToOpponent());
        return true;
    }

    private IEnumerator MoveToOpponent()
    {
        Vector3 destination =
            opponentSkillsHolder.TransformPoint(cameraOffset);

        Vector3 direction =
            opponentSkillsHolder.position - destination;

        Quaternion rotation =
            direction.sqrMagnitude > 0.001f
                ? Quaternion.LookRotation(direction.normalized)
                : playerCamera.transform.rotation;

        yield return AnimateCamera(destination, rotation);

        busy = false;
    }

    public void ConfirmSelection(
        GameObject selectedCard,
        Action destroyAction)
    {
        if (!CanSelectCard || selectedCard == null)
            return;

        busy = true;

        StartCoroutine(
            ConfirmRoutine(selectedCard, destroyAction));
    }

    private IEnumerator ConfirmRoutine(
        GameObject selectedCard,
        Action destroyAction)
    {
        yield return new WaitForSeconds(revealDuration);

        destroyAction?.Invoke();

        yield return AnimateCamera(
            originalPosition,
            originalRotation);

        selecting = false;
        busy = false;

        if (tutorialLookController != null)
            tutorialLookController.enabled = true;
    }

    private IEnumerator AnimateCamera(
        Vector3 targetPosition,
        Quaternion targetRotation)
    {
        Vector3 startPosition =
            playerCamera.transform.position;

        Quaternion startRotation =
            playerCamera.transform.rotation;

        float elapsed = 0f;
        float duration = Mathf.Max(
            0.01f, transitionDuration);

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(elapsed / duration);
            t = t * t * (3f - 2f * t);

            playerCamera.transform.position =
                Vector3.Lerp(
                    startPosition, targetPosition, t);

            playerCamera.transform.rotation =
                Quaternion.Slerp(
                    startRotation, targetRotation, t);

            yield return null;
        }

        playerCamera.transform.SetPositionAndRotation(
            targetPosition,
            targetRotation);
    }
}
