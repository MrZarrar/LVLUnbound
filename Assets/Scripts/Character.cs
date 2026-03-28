using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;
using System.Collections.Generic;
public class Character : MonoBehaviour
{
    // Cached ability components — resolved in Start().
    [HideInInspector] public AbilityController abilityController;
    [HideInInspector] public PlayerAbilityInventory abilityInventory;

    private InputAction ability1Action;
    private InputAction ability2Action;
    private InputAction ability3Action;
    private InputAction ability4Action;
    private InputAction rangedAttackAction;
    [Header("Controls")]
    public float playerSpeed = 5.0f;
    public float crouchSpeed = 2.0f;
    public float jumpHeight = 0.8f;
    public float gravityMultiplier = 2;
    public float rotationSpeed = 5f;
    public float jumpStaminaCost = 15f;

    [HideInInspector] public float sprintSpeed = 7.0f;
    [HideInInspector] public float staminaDrainRate = 30f;
    [HideInInspector] public float staminaRegenRate = 5f;
    public GameObject chargeVFX;
    public GameObject healVFX;

    [Header("Audio")]
    [SerializeField] private AudioClip[] footstepClips;
    [SerializeField] private AudioClip jumpClip;
    [SerializeField] private AudioClip landClip;
    [SerializeField] private AudioClip chargingLoopClip;
    [SerializeField] private AudioClip healingLoopClip;
    [SerializeField] private AudioSource loopSource;


    // too high of velocity damp time can cause sliding 
    [Header("Animation Smoothing")]
    [Range(0, 1)]
    public float speedDampTime = 0.1f;
    [Range(0, 1)]
    public float velocityDampTime = 0.1f;
    [Range(0, 1)]
    public float rotationDampTime = 0.2f;
    [Range(0, 1)]
    public float airControl = 0.5f;

    public StateMachine movementSM;
    public StandingState standing;
    public JumpingState jumping;
    public CrouchingState crouching;
    public LandingState landing;
    public SprintState sprinting;
    public SprintJumpState sprintjumping;
    public CombatState combatting;
    public AttackState attacking;

    public CastingState casting;

    public ChargingState charging;
    public HealingState healing;


    [HideInInspector]
    public State previousMovementState;

    [HideInInspector]
    public float gravityValue = -9.81f;
    [HideInInspector]
    public float normalColliderHeight;
    [HideInInspector]
    public Vector3 normalColliderCenter;
    [HideInInspector]
    public CharacterController controller;
    [HideInInspector]
    public PlayerInput playerInput;
    [HideInInspector]
    public Transform cameraTransform;
    [HideInInspector]
    public Animator animator;
    [HideInInspector]
    public Vector3 playerVelocity;

    [HideInInspector]
    public HealthSystem healthSystem;

    [HideInInspector]
    public PlayerStats playerStats;


    private float speedModifier = 1.0f;
    private Coroutine slowCoroutine;

    private void Start()
    {
        controller = GetComponent<CharacterController>();
        animator = GetComponent<Animator>();
        playerInput = GetComponent<PlayerInput>();
        if (loopSource != null) loopSource.spatialBlend = 1f;
        cameraTransform = Camera.main.transform;

        healthSystem = GetComponent<HealthSystem>();
        playerStats = GetComponent<PlayerStats>();
        abilityController = GetComponent<AbilityController>();
        abilityInventory = GetComponent<PlayerAbilityInventory>();

        ability1Action = playerInput.actions["Ability1"];
        ability2Action = playerInput.actions["Ability2"];
        ability3Action = playerInput.actions["Ability3"];
        ability4Action = playerInput.actions["Ability4"];
        rangedAttackAction = playerInput.actions["RangedAttack"];

        movementSM = new StateMachine();
        standing = new StandingState(this, movementSM);
        jumping = new JumpingState(this, movementSM);
        crouching = new CrouchingState(this, movementSM);
        landing = new LandingState(this, movementSM);
        sprinting = new SprintState(this, movementSM);
        sprintjumping = new SprintJumpState(this, movementSM);
        combatting = new CombatState(this, movementSM);
        attacking = new AttackState(this, movementSM);
        casting = new CastingState(this, movementSM);
        charging = new ChargingState(this, movementSM);
        healing = new HealingState(this, movementSM);


        movementSM.Initialize(standing);

        normalColliderHeight = controller.height;
        normalColliderCenter = controller.center;
        gravityValue *= gravityMultiplier;
    }

    private void Update()
    {
        movementSM.currentState.HandleInput();
        movementSM.currentState.LogicUpdate();
        HandleAbilityInput();
    }

    private void HandleAbilityInput()
    {
        if (abilityController == null) return;
        if (GameManager.instance != null && GameManager.instance.IsDialogueOpen) return;

        if (ability1Action.triggered) abilityController.UseAbility(0, null);
        if (ability2Action.triggered) abilityController.UseAbility(1, null);
        if (ability3Action.triggered) abilityController.UseAbility(2, null);
        if (ability4Action.triggered) abilityController.UseAbility(3, null);

        if (rangedAttackAction.triggered)
        {
            string castTrigger = (movementSM.currentState == combatting) ? "cast" : "cast1";
            animator.SetTrigger(castTrigger);
        }
    }

    private void FixedUpdate()
    {
        movementSM.currentState.PhysicsUpdate(speedModifier);
    }

    public void SetMovementStats(float newSprintSpeed, float newStaminaRegen, float newStaminaDrain)
    {
        sprintSpeed = newSprintSpeed;
        staminaRegenRate = newStaminaRegen;
        staminaDrainRate = newStaminaDrain;
    }
    
    public void ApplySlowdown(float duration, float slowAmount)
    {
        if (slowCoroutine != null)
        {
            StopCoroutine(slowCoroutine);
        }
        slowCoroutine = StartCoroutine(SlowdownRoutine(duration, slowAmount));
    }

    private IEnumerator SlowdownRoutine(float duration, float slowAmount)
    {
        speedModifier = 1.0f - slowAmount;

        yield return new WaitForSeconds(duration);

        speedModifier = 1.0f;
        slowCoroutine = null;
    }


    public void PlaySwordDraw()   => AudioManager.Instance?.PlaySwordDraw(transform.position);
    public void PlaySwordSheath() => AudioManager.Instance?.PlaySwordSheath(transform.position);

    public void PlayFootstep()
    {
        if (footstepClips == null || footstepClips.Length == 0) return;
        AudioClip clip = footstepClips[Random.Range(0, footstepClips.Length)];
        AudioSource.PlayClipAtPoint(clip, transform.position, 0.7f);
    }

    public void PlayJumpSound()
    {
        if (jumpClip != null) AudioSource.PlayClipAtPoint(jumpClip, transform.position);
    }

    public void PlayLandSound()
    {
        if (landClip != null) AudioSource.PlayClipAtPoint(landClip, transform.position);
    }

    public void StartChargingSound()
    {
        if (loopSource == null || chargingLoopClip == null) return;
        loopSource.clip = chargingLoopClip;
        loopSource.loop = true;
        loopSource.Play();
    }

    public void StopChargingSound()
    {
        if (loopSource != null && loopSource.clip == chargingLoopClip)
            loopSource.Stop();
    }

    public void StartHealingSound()
    {
        if (loopSource == null || healingLoopClip == null) return;
        loopSource.clip = healingLoopClip;
        loopSource.loop = true;
        loopSource.Play();
    }

    public void StopHealingSound()
    {
        if (loopSource != null && loopSource.clip == healingLoopClip)
            loopSource.Stop();
    }
}
 