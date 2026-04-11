using UnityEngine;

// Keeps a world-space canvas facing the camera so health bars and prompts
// are always readable regardless of the player's viewing angle.
public class Billboard : MonoBehaviour
{
    private Canvas canvas;
    private Transform _cachedCamTransform;

    void Awake()
    {
        canvas = GetComponent<Canvas>();

        Camera cam = Camera.main;
        if (canvas.worldCamera == null)
        {
            canvas.worldCamera = cam;
        }
        _cachedCamTransform = cam != null ? cam.transform : null;
    }

    void LateUpdate()
    {
        if (_cachedCamTransform != null)
        {
            transform.LookAt(transform.position + _cachedCamTransform.forward);
        }
    }
}
