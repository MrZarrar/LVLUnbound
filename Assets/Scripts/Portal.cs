using System.Collections; 
using System.Collections.Generic; 
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

// Scene transition trigger with level gating and contextual UI.
// Portal info (name, recommended level) fades in when the player faces it within range.
// Enforces a minimum level requirement and shows a popup if the player is too low.
public class Portal : MonoBehaviour
{
    public enum SpawnTargetType
    {
        PortalID,
        SpawnPointID
    }
    public string portalID;
    [SerializeField] private string sceneToLoad;

    [SerializeField] private SpawnTargetType spawnType;

    [SerializeField] private string targetPortalID;

    [SerializeField] private string targetSpawnPointID;

    private Collider portalCollider;

    [Header("Portal Info UI")]
    [SerializeField] private Canvas infoCanvas;
    [SerializeField] private TextMeshProUGUI infoText;
    [SerializeField] private string portalName;
    [SerializeField] private int recommendedLevel = 1;
    [SerializeField] private int minimumLevel = 1;
    [SerializeField] private GameObject levelTooLowPopup;
    [SerializeField] private float displayDistance = 6f;
    [SerializeField] private float lookDotThreshold = 0.85f;

    private Transform playerTransform;



    [Header("Audio")]
    [SerializeField] private AudioClip portalEnterClip;
    [SerializeField] private AudioClip levelTooLowClip;

    [Header("VFX")]
    [SerializeField] private GameObject activationVFX;

    private bool isPlayerInTrigger = false;

    void Awake()
    {
        portalCollider = GetComponent<Collider>();

        if (infoCanvas != null)
        {
            infoCanvas.gameObject.SetActive(false);
        }
        if (levelTooLowPopup != null)
        {
            levelTooLowPopup.SetActive(false);
        }
    }

    void Update()
    {
        if (playerTransform == null)
        {
            GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj != null)
            {
                playerTransform = playerObj.transform;
            }
        }

        if (playerTransform == null || infoCanvas == null || infoText == null)
        {
            return;
        }

        // If the level-too-low popup is showing, hide ONLY the info text (not the whole canvas)
        if (levelTooLowPopup != null && levelTooLowPopup.activeSelf)
        {
            if (infoText.gameObject.activeSelf)
            {
                infoText.gameObject.SetActive(false);
            }
            return;
        }

        Vector3 toPortal = transform.position - playerTransform.position;
        float distance = toPortal.magnitude;

        if (distance > displayDistance)
        {
            if (infoCanvas.gameObject.activeSelf)
            {
                infoCanvas.gameObject.SetActive(false);
            }
            return;
        }

        Camera cam = Camera.main;
        if (cam == null)
        {
            return;
        }

        Vector3 camForward = cam.transform.forward;
        Vector3 dirToPortal = (transform.position - cam.transform.position).normalized;
        float dot = Vector3.Dot(camForward, dirToPortal);

        bool isLookingAtPortal = dot >= lookDotThreshold;

        if (isLookingAtPortal)
        {
            infoText.text = $"{portalName}\nRecommended Level: {recommendedLevel}";
            if (!infoText.gameObject.activeSelf)
            {
                infoText.gameObject.SetActive(true);
            }
            if (!infoCanvas.gameObject.activeSelf)
            {
                infoCanvas.gameObject.SetActive(true);
            }
        }
        else
        {
            if (infoCanvas.gameObject.activeSelf)
            {
                infoCanvas.gameObject.SetActive(false);
            }
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {

            isPlayerInTrigger = true;
            if (!CanPlayerEnter(other))
            {
                return;
            }
            StartLoadingScene();
        }
    }

    private bool CanPlayerEnter(Collider playerCollider)
    {
        PlayerStats stats = playerCollider.GetComponent<PlayerStats>();
        if (stats == null)
        {
            return true;
        }

        if (stats.level < minimumLevel)
        {
            if (levelTooLowClip != null) AudioSource.PlayClipAtPoint(levelTooLowClip, transform.position);
            if (levelTooLowPopup != null)
            {
                levelTooLowPopup.SetActive(true);
                StartCoroutine(HideLevelTooLowPopupAfterDelay(2.0f));
            }
            return false;
        }

        return true;
    }

    private IEnumerator HideLevelTooLowPopupAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);
        if (levelTooLowPopup != null)
        {
            levelTooLowPopup.SetActive(false);
        }
    }

    private void StartLoadingScene()
    {
        if (string.IsNullOrEmpty(sceneToLoad))
        {
            Debug.LogError("This portal has no 'Scene To Load' set!");
            return;
        }

        if (portalEnterClip != null) AudioSource.PlayClipAtPoint(portalEnterClip, transform.position);

        if (activationVFX != null)
        {
            Instantiate(activationVFX, transform.position, transform.rotation);
        }

        GameManager.instance.LoadScene(sceneToLoad, spawnType, targetPortalID, targetSpawnPointID);
    }

    public void StartCooldown(float duration = 10f)
    {
        StartCoroutine(CooldownRoutine(duration));
    }
    
    private IEnumerator CooldownRoutine(float duration)
    {
        if (portalCollider != null)
            portalCollider.enabled = false;
        
        yield return new WaitForSeconds(duration);

        if (portalCollider != null)
            portalCollider.enabled = true;
    }
}