
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;
using TMPro;

public class SkillCardClick : MonoBehaviour
{
    private int ownerPlayer = -1;
    private int skillIndex = -1;
    private int skillId = -1;

    private static int lastClickFrame = -1;
    private static int selectedDestroyerIndex = -1;
    private static int selectingPlayer = -1;
    private static SkillDestroyerCamera activeCamera;

    private TMP_Text skillText;
    private bool revealed;

    public void Setup(int owner, int index, int skill)
    {
        ownerPlayer = owner;
        skillIndex = index;
        skillId = skill;

        skillText = GetComponentInChildren<TMP_Text>();

        BoardGameManager game = BoardGameManager.Instance;

        if (game != null && skillText != null)
        {
            bool isOpponent =
                ownerPlayer != game.GetLocalPlayerNumber();

            skillText.text = isOpponent
                ? "?"
                : BoardGameManager.GetSkillName(skillId);
        }
    }

    public void RevealCard()
    {
        revealed = true;

        if (skillText != null)
        {
            skillText.text =
                BoardGameManager.GetSkillName(skillId);
        }
    }

    private void Update()
    {
        if (Mouse.current == null ||
            !Mouse.current.leftButton.wasPressedThisFrame)
            return;

        if (lastClickFrame == Time.frameCount)
            return;

        BoardGameManager game = BoardGameManager.Instance;

        if (game == null || !game.IsSpawned)
            return;

        int localPlayer = game.GetLocalPlayerNumber();

        if (localPlayer < 0)
            return;

        if (EventSystem.current != null &&
            EventSystem.current.IsPointerOverGameObject())
            return;

        Camera cam = FindLocalCamera(localPlayer);

        if (cam == null)
            return;

        Ray ray = cam.ScreenPointToRay(
            Mouse.current.position.ReadValue()
        );

        RaycastHit[] hits = Physics.RaycastAll(
            ray,
            1000f,
            ~0,
            QueryTriggerInteraction.Collide
        );

        SkillCardClick nearestCard = null;
        float nearestDistance = float.PositiveInfinity;

        foreach (RaycastHit hit in hits)
        {
            SkillCardClick clickedCard =
                hit.collider.GetComponentInParent<SkillCardClick>();

            if (clickedCard == null ||
                hit.distance >= nearestDistance)
                continue;

            nearestCard = clickedCard;
            nearestDistance = hit.distance;
        }

        if (nearestCard != this)
            return;

        lastClickFrame = Time.frameCount;

        HandleClick(game, localPlayer);
    }

    private Camera FindLocalCamera(int localPlayer)
    {
        string playerName =
            localPlayer == 0 ? "Player1" : "Player2";

        OnlinePlayerCamera[] controllers =
            FindObjectsByType<OnlinePlayerCamera>(
                FindObjectsSortMode.None
            );

        foreach (OnlinePlayerCamera controller in controllers)
        {
            string objectName = controller.gameObject.name.Replace(" ", "");

            if (objectName != playerName)
                continue;

            Camera cam =
                controller.GetComponentInChildren<Camera>(true);

            if (cam != null && cam.isActiveAndEnabled)
                return cam;
        }

        return null;
    }

    private SkillDestroyerCamera FindDestroyerCamera(
        int localPlayer)
    {
        SkillDestroyerCamera[] controllers =
            FindObjectsByType<SkillDestroyerCamera>(
                FindObjectsSortMode.None
            );

        string playerName =
            localPlayer == 0 ? "Player1" : "Player2";

        foreach (SkillDestroyerCamera controller in controllers)
        {
            if (controller.gameObject.name.Replace(" ", "") ==
                playerName)
                return controller;
        }

        return null;
    }

    private void HandleClick(
        BoardGameManager game,
        int localPlayer)
    {
        if (!game.GameStarted.Value ||
            !game.TargetSelected.Value ||
            game.RoundEnded.Value ||
            game.GameFinished.Value ||
            game.IsLocalPlayerBlocked())
        {
            CancelSelection();
            return;
        }

        if (selectedDestroyerIndex >= 0 &&
            selectingPlayer == localPlayer)
        {
            if (!game.IsMyTurn() || game.ShopOpen.Value)
            {
                CancelSelection();
                return;
            }

            if (ownerPlayer != localPlayer)
            {
                if (activeCamera != null)
                {
                    activeCamera.ConfirmSelection(
                        this,
                        selectedDestroyerIndex,
                        skillIndex
                    );
                }

                selectedDestroyerIndex = -1;
                selectingPlayer = -1;
                activeCamera = null;
                return;
            }

            if (skillIndex == selectedDestroyerIndex)
            {
                CancelSelection();
                return;
            }

            return;
        }

        if (ownerPlayer != localPlayer)
            return;

        if (skillId == (int)SkillType.TargetBreaker)
        {
            if (game.TargetNumber.Value > 3)
                game.UseTargetBreakerRpc(skillIndex);

            return;
        }

        if (skillId == (int)SkillType.DoubleDraw)
        {
            game.UseDoubleDrawRpc(skillIndex);
            return;
        }

        if (skillId == (int)SkillType.TurnBlock)
        {
            game.UseTurnBlockRpc(skillIndex);
            return;
        }

        if (skillId == (int)SkillType.TotalBooster)
        {
            game.UseTotalBoosterRpc(skillIndex);
            return;
        }

        if (!game.IsMyTurn() || game.ShopOpen.Value)
            return;

        if (skillId == (int)SkillType.SecondChance)
        {
            game.UseSecondChanceRpc(skillIndex);
            return;
        }

        if (skillId == (int)SkillType.SkillDestroyer)
        {
            int opponentCount = localPlayer == 0
                ? game.Player2OwnedSkills.Count
                : game.Player1OwnedSkills.Count;

            if (opponentCount == 0)
            {
                Debug.Log("Opponent has no skills to destroy.");
                return;
            }

            SkillDestroyerCamera controller =
                FindDestroyerCamera(localPlayer);

            if (controller == null ||
                !controller.BeginSelection())
            {
                Debug.LogWarning(
                    "Skill Destroyer camera is not configured."
                );
                return;
            }

            selectedDestroyerIndex = skillIndex;
            selectingPlayer = localPlayer;
            activeCamera = controller;

            Debug.Log(
                "SKILL DESTROYER: Select an opponent card."
            );
        }
    }

    private static void CancelSelection()
    {
        if (activeCamera != null)
            activeCamera.CancelSelection();

        selectedDestroyerIndex = -1;
        selectingPlayer = -1;
        activeCamera = null;
    }
}
