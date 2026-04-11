using UnityEngine;

// Mana-to-health conversion state - entered from Crouching.
// Drains mana at manaCostPerSecond and converts it to health at healthPerSecond.
// Exits automatically if mana runs out or health is full.
public class HealingState : State
{
    private GameObject activeVFX;

    float gravityValue;
    Vector3 currentVelocity;
    bool grounded;
    float playerSpeed;
    Vector3 cVelocity;

    const float crouchHeight = 1.0f;      
    static readonly Vector3 crouchCenter = new Vector3(0f, 0.65f, 0f);


    private float healthPerSecond = 20f; // How much HP you heal
    private float manaCostPerSecond = 30f; // How much mana it costs

    public HealingState(Character _character, StateMachine _stateMachine) : base(_character, _stateMachine)
    {
        character = _character;
        stateMachine = _stateMachine;
    }

    public override void Enter()
    {
        base.Enter();

        character.StartHealingSound();

        if (character.healVFX != null)
        {
            activeVFX = Object.Instantiate(character.healVFX, character.transform);
        }

        input = Vector2.zero;
        currentVelocity = Vector3.zero;
        gravityVelocity.y = 0;
        playerSpeed = character.playerSpeed * 0.25f; 
        grounded = character.controller.isGrounded;
        gravityValue = character.gravityValue;
    }

    public override void HandleInput()
    {
        base.HandleInput();

        input = moveAction.ReadValue<Vector2>();
        velocity = new Vector3(input.x, 0, input.y);
        velocity = velocity.x * character.cameraTransform.right.normalized + velocity.z * character.cameraTransform.forward.normalized;
        velocity.y = 0f;


        if (!chargeManaAction.IsPressed() || character.healthSystem.IsHealthFull())
        {
            stateMachine.ChangeState(character.standing);
        }
    }

    public override void LogicUpdate()
    {
        base.LogicUpdate();


        float manaToCost = manaCostPerSecond * Time.deltaTime;
        float healthToRegen = healthPerSecond * Time.deltaTime;

        if (character.healthSystem.TryUseMana(manaToCost))
        {
            character.healthSystem.RegenerateHealth(healthToRegen);
        }
        else
        {
            stateMachine.ChangeState(character.standing);
        }

        character.animator.SetFloat("speed", input.magnitude, character.speedDampTime, Time.deltaTime);
    }


    public override void Exit()
    {
        base.Exit();

        character.animator.SetTrigger("move");
        character.controller.height = character.normalColliderHeight;
        character.controller.center = character.normalColliderCenter;
        character.StopHealingSound();

        if (activeVFX != null)
        {
            Object.Destroy(activeVFX);
        }
    }
}