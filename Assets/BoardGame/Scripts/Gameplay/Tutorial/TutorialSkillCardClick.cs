
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;

public class TutorialSkillCardClick : MonoBehaviour
{
    private TutorialManager tutorial;
    private int cardIndex;
    private bool opponentCard;

    public void Setup(
        TutorialManager manager,
        int index,
        bool isOpponent)
    {
        tutorial = manager;
        cardIndex = index;
        opponentCard = isOpponent;
    }

    private void Update()
    {
        if (tutorial == null ||
            Mouse.current == null ||
            !Mouse.current.leftButton.wasPressedThisFrame)
            return;

        if (EventSystem.current != null &&
            EventSystem.current.IsPointerOverGameObject())
            return;

        Camera cam = Camera.main;

        if (cam == null)
            return;

        Ray ray = cam.ScreenPointToRay(
            Mouse.current.position.ReadValue());

        RaycastHit[] hits = Physics.RaycastAll(
            ray, 1000f, ~0,
            QueryTriggerInteraction.Collide);

        TutorialSkillCardClick nearest = null;
        float distance = float.PositiveInfinity;

        foreach (RaycastHit hit in hits)
        {
            TutorialSkillCardClick clicked =
                hit.collider.GetComponentInParent<
                    TutorialSkillCardClick>();

            if (clicked == null ||
                hit.distance >= distance)
                continue;

            nearest = clicked;
            distance = hit.distance;
        }

        if (nearest != this)
            return;

        if (opponentCard)
            tutorial.OnOpponentSkillClicked(
                gameObject, cardIndex);
        else
            tutorial.UseSkill(cardIndex);
    }
}
