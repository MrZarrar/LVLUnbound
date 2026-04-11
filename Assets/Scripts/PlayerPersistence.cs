using UnityEngine;

// Keeps the player GameObject alive across scene loads.
// Separate from GameManager so the player's components can be accessed
// directly via PlayerPersistence.instance without coupling to game state.
public class PlayerPersistence : MonoBehaviour
{
    public static PlayerPersistence instance;

    void Awake()
    {
        // Check if a Player already exists
        if (instance == null)
        {
            // If not, THIS is the main player.
            instance = this;
            
            // Mark it to survive scene loads
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            //destroy duplicate
            Destroy(gameObject);
        }
    }
}