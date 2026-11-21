
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;

public class TutorialCardClick : MonoBehaviour
{
    private TutorialManager tutorial;

    public void Setup(TutorialManager manager)
    {
        tutorial = manager;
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

        TutorialCardClick nearest = null;
        float distance = float.PositiveInfinity;

        foreach (RaycastHit hit in hits)
        {
            TutorialCardClick clicked =
                hit.collider.GetComponentInParent<TutorialCardClick>();

            if (clicked == null ||
                hit.distance >= distance)
                continue;

            nearest = clicked;
            distance = hit.distance;
        }

        if (nearest == this)
            tutorial.OnDeckClicked();
    }
}
