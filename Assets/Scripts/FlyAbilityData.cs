using UnityEngine;

// Toggles the player in and out of FlyingState.
// Flight config values (speed, sounds, VFX) are passed to Character.SetFlightConfig()
// each time flight is activated so they stay in sync with ScriptableObject fields.
[CreateAssetMenu(fileName = "FlyAbilityData", menuName = "Abilities/Fly")]
public class FlyAbilityData : AbilityData
{
    [Header("Flight Settings")]
    [Tooltip("Horizontal movement speed during normal flight.")]
    public float flightSpeed = 5f;

    [Tooltip("Horizontal movement speed during boosted flight (Shift).")]
    public float boostSpeed = 10f;

    [Tooltip("Stamina drained per second during boosted flight.")]
    public float boostStaminaDrain = 90f;

    [Tooltip("Vertical speed when ascending (E key).")]
    public float ascendSpeed = 5f;

    [Tooltip("Vertical speed when descending (Q key).")]
    public float descendSpeed = 5f;

    [Tooltip("Initial upward burst speed applied automatically when flight activates.")]
    public float launchSpeed = 8f;

    [Header("Flight VFX")]
    [Tooltip("Persistent aura VFX parented to the player during flight.")]
    public GameObject flightAuraVFX;

    [Header("Flight Audio")]
    [Tooltip("Looping wind/flight sound played for the duration of flight.")]
    public AudioClip flightLoopClip;

    [Tooltip("One-shot sound played when entering fast fly (sonic boom).")]
    public AudioClip sonicBoomClip;

    [Tooltip("Sound played on landing after flight.")]
    public AudioClip flyLandClip;

    public override void Execute(GameObject caster, GameObject target)
    {
        Character character = caster.GetComponent<Character>();
        if (character == null) return;

        // Toggle: if already flying, exit flight
        if (character.isFlying)
        {
            character.ExitFlight();
            return;
        }

        // If entering flight from combat, sheath the weapon first so the
        // animator combat layer is clean when standing is restored after landing
        if (character.movementSM.currentState == character.combatting)
        {
            character.animator.SetTrigger("sheathWeapon");
            EquipmentSystem eq = caster.GetComponent<EquipmentSystem>();
            if (eq != null) eq.SheathWeapon();
        }

        // Pass config to Character for FlyingState to read
        character.SetFlightConfig(ascendSpeed, descendSpeed, launchSpeed, flightSpeed, boostSpeed, boostStaminaDrain, flightAuraVFX, flightLoopClip, sonicBoomClip, flyLandClip);

        // Transition to flying state
        character.movementSM.ChangeState(character.flying);
    }
}
