
using System.Collections;
using UnityEngine;

public class SkillDestroyerCamera : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private OnlinePlayerCamera lookController;
    [SerializeField] private Camera playerCamera;
    [SerializeField] private Camera opponentCamera;
    [SerializeField] private Transform opponentSkillsHolder;

    [Header("Cinematic Position")]
    [SerializeField] private Vector3 opponentCameraOffset =
        new Vector3(0.6f, 0f, 0f);

    [Header("Transition")]
    [SerializeField] private float transitionDuration = 0.8f;
    [SerializeField] private float revealDuration = 1f;

    private Vector3 originalPosition;
    private Quaternion originalRotation;

    private Coroutine sequence;
    private bool selecting;
    private bool busy;

    public bool IsSelecting => selecting;

    private void Awake()
    {
        if (lookController == null)
            lookController = GetComponent<OnlinePlayerCamera>();
    }

    public bool BeginSelection()
    {
        if (selecting || busy ||
            playerCamera == null ||
            opponentCamera == null ||
            opponentSkillsHolder == null ||
            lookController == null ||
            !playerCamera.isActiveAndEnabled)
        {
            Debug.LogWarning(
                "Skill Destroyer camera references are missing."
            );
            return false;
        }

        originalPosition = playerCamera.transform.position;
        originalRotation = playerCamera.transform.rotation;

        selecting = true;
        busy = true;

        lookController.SetCameraLocked(true);

        sequence = StartCoroutine(MoveToOpponent());
        return true;
    }

    private IEnumerator MoveToOpponent()
    {
        Vector3 destination =
            opponentCamera.transform.TransformPoint(
                opponentCameraOffset
            );

        Quaternion targetRotation =
            GetCardsLookRotation(destination);

        yield return AnimateCamera(
            destination,
            targetRotation
        );

        busy = false;
        sequence = null;
    }

    private Quaternion GetCardsLookRotation(Vector3 fromPosition)
    {
        Vector3 center = Vector3.zero;
        int count = 0;

        SkillCardClick[] cards =
            opponentSkillsHolder.GetComponentsInChildren<SkillCardClick>();

        foreach (SkillCardClick card in cards)
        {
            if (card == null || !card.gameObject.activeInHierarchy)
                continue;

            center += card.transform.position;
            count++;
        }

        if (count > 0)
            center /= count;
        else
            center = opponentSkillsHolder.position;

        Vector3 direction = center - fromPosition;

        if (direction.sqrMagnitude < 0.001f)
            return playerCamera.transform.rotation;

        return Quaternion.LookRotation(direction.normalized);
    }

    private IEnumerator AnimateCamera(
        Vector3 targetPosition,
        Quaternion targetRotation)
    {
        Vector3 startPosition = playerCamera.transform.position;
        Quaternion startRotation = playerCamera.transform.rotation;

        float elapsed = 0f;
        float duration = Mathf.Max(0.01f, transitionDuration);

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(elapsed / duration);
            t = t * t * (3f - 2f * t);

            playerCamera.transform.position =
                Vector3.Lerp(
                    startPosition,
                    targetPosition,
                    t
                );

            playerCamera.transform.rotation =
                Quaternion.Slerp(
                    startRotation,
                    targetRotation,
                    t
                );

            yield return null;
        }

        playerCamera.transform.SetPositionAndRotation(
            targetPosition,
            targetRotation
        );
    }

    public void ConfirmSelection(
        SkillCardClick selectedCard,
        int destroyerIndex,
        int targetIndex)
    {
        if (!selecting || busy || selectedCard == null)
            return;

        busy = true;

        sequence = StartCoroutine(
            ConfirmRoutine(
                selectedCard,
                destroyerIndex,
                targetIndex
            )
        );
    }

    private IEnumerator ConfirmRoutine(
        SkillCardClick selectedCard,
        int destroyerIndex,
        int targetIndex)
    {
        selectedCard.RevealCard();

        yield return new WaitForSeconds(revealDuration);

        BoardGameManager game = BoardGameManager.Instance;

        if (game != null &&
            game.IsSpawned &&
            game.IsMyTurn() &&
            !game.ShopOpen.Value)
        {
            game.DestroyOpponentSkillRpc(
                destroyerIndex,
                targetIndex
            );
        }

        yield return ReturnToPlayer();

        selecting = false;
        busy = false;
        sequence = null;
    }

    public void CancelSelection()
    {
        if (!selecting || busy)
            return;

        busy = true;
        sequence = StartCoroutine(CancelRoutine());
    }

    private IEnumerator CancelRoutine()
    {
        yield return ReturnToPlayer();

        selecting = false;
        busy = false;
        sequence = null;
    }

    private IEnumerator ReturnToPlayer()
    {
        yield return AnimateCamera(
            originalPosition,
            originalRotation
        );

        lookController.SetCameraLocked(false);
    }
}
