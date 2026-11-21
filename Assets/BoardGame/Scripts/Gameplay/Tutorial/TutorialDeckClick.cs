
using UnityEngine;

public class TutorialDeckClick : MonoBehaviour
{
    [SerializeField] private TutorialManager tutorial;

    public void Setup(TutorialManager manager)
    {
        tutorial = manager;
    }

    private void OnMouseDown()
    {
        if (tutorial != null)
            tutorial.OnDeckClicked();
    }
}
