using UnityEngine;

public class HowToPlayTabController : MonoBehaviour
{
    [SerializeField] private GameObject controlsContent;
    [SerializeField] private GameObject aboutContent;

    public void ShowControls()
    {
        if (controlsContent != null) controlsContent.SetActive(true);
        if (aboutContent    != null) aboutContent.SetActive(false);
    }

    public void ShowAbout()
    {
        if (controlsContent != null) controlsContent.SetActive(false);
        if (aboutContent    != null) aboutContent.SetActive(true);
    }

    void OnEnable()
    {
        ShowControls();
    }
}
