
using UnityEngine;
using UnityEngine.EventSystems;

public class TutorialTableClick : MonoBehaviour
{
    [SerializeField] private TutorialManager tutorial;

    public void Setup(TutorialManager manager)
    {
        tutorial = manager;
    }

    private void Awake()
    {
        if (tutorial == null)
            tutorial = FindFirstObjectByType<TutorialManager>();
    }

    private void OnMouseDown()
    {
        if (EventSystem.current != null &&
            EventSystem.current.IsPointerOverGameObject())
            return;

        if (tutorial == null)
            return;

        tutorial.PassTurn();
    }
}
