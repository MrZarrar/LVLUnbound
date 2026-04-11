using UnityEngine;

public class ChargingState : State
{
    private GameObject activeVFX;

    float gravityValue;
    Vector3 currentVelocity;
    bool grounded;
    float playerSpeed;
    Vector3 cVelocity;

    private float baseManaRegen = 3.0f; 
    private float bonusManaPerInt = 0.5f;

    public ChargingState(Character _character, StateMachine _stateMachine) : base(_character, _stateMachine)
    {
        character = _character;
        stateMachine = _stateMachine;
    }

    public override void Enter()
    {
        base.Enter();

        character.animator.SetBool("isCharging", true);
        character.StartChargingSound();

        if (character.chargeVFX != null)
        {
            activeVFX = Object.Instantiate(character.chargeVFX, character.transform);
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


        if (!chargeManaAction.IsPressed() || character.healthSystem.IsManaFull())
        {
            stateMachine.ChangeState(character.previousMovementState);
        }
    }

    public override void LogicUpdate()
    {
        base.LogicUpdate();

        int intelligenceValue = character.playerStats.intelligence.GetValue();

        // Mana regen scales with INT: base 3/s + 0.5/s per INT point.
        // e.g. 10 INT = 8/s, 20 INT = 13/s.
        float regenAmount = baseManaRegen + (intelligenceValue * bonusManaPerInt);
        
        character.healthSystem.RegenerateMana(regenAmount * Time.deltaTime);

        character.animator.SetFloat("speed", input.magnitude, character.speedDampTime, Time.deltaTime);
    }


    public override void Exit()
    {
        base.Exit();

        character.animator.SetBool("isCharging", false);
        character.animator.SetTrigger("move");
        character.StopChargingSound();

        if (activeVFX != null)
        {
            Object.Destroy(activeVFX);
        }
    }
}