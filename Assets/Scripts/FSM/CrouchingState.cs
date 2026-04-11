using UnityEngine;

// Crouching state - shrinks the CharacterController collider and slows movement.
// Prevents standing if a ceiling is detected above via raycast.
public class CrouchingState : State
{
    float playerSpeed;
    bool belowCeiling;
    bool grounded;
    float gravityValue;
    Vector3 currentVelocity;

    // store original collider
    float originalHeight;
    Vector3 originalCenter;

    private bool isExitingToHeal = false;
    const float crouchHeight = 1.0f;      
    static readonly Vector3 crouchCenter = new Vector3(0f, 0.65f, 0f); 

    public CrouchingState(Character _character, StateMachine _stateMachine) : base(_character, _stateMachine)
    {
    }

    public override void Enter()
    {
        base.Enter();
        isExitingToHeal = false;
        character.ResetCast();
        character.animator.SetBool("isCrouching", true);
        gravityVelocity.y = 0;
        playerSpeed = character.crouchSpeed;

        // Save original collider
        originalHeight = character.controller.height;
        originalCenter = character.controller.center;

        // Apply crouch collider settings
        character.controller.height = crouchHeight;
        character.controller.center = crouchCenter;

        grounded = character.controller.isGrounded;
        gravityValue = character.gravityValue;
    }

    public override void Exit()
    {
        base.Exit();

        character.ResetCast();

        if (!isExitingToHeal)
        {
            character.animator.SetBool("isCrouching", false);

            // Restore normal collider using the saved values from Character.cs
            character.controller.height = character.normalColliderHeight;
            character.controller.center = character.normalColliderCenter;
        }


        gravityVelocity.y = 0f;
    }

    public override void HandleInput()
    {
        base.HandleInput();

        input = moveAction.ReadValue<Vector2>();
        velocity = new Vector3(input.x, 0, input.y);
        velocity = velocity.x * character.cameraTransform.right.normalized + velocity.z * character.cameraTransform.forward.normalized;
        velocity.y = 0f;

        if (crouchAction.triggered && !belowCeiling)
        {
            stateMachine.ChangeState(character.standing);
            return;
        }

        if (chargeManaAction.triggered)
        {
            isExitingToHeal = true;
            stateMachine.ChangeState(character.healing);
            return;
        }
    }

    public override void LogicUpdate()
    {
        base.LogicUpdate();
        character.animator.SetFloat("speed", input.magnitude, character.speedDampTime, Time.deltaTime);

        if (!character.healthSystem.IsStaminaFull())
        {
            character.healthSystem.RegenerateStamina(character.staminaRegenRate * Time.deltaTime);
        }
    }

    public override void PhysicsUpdate(float speedModifier)
    {
        base.PhysicsUpdate(speedModifier);

        // Check for ceiling before standing
        belowCeiling = Physics.Raycast(
            character.transform.position + Vector3.up * (crouchHeight / 2f),
            Vector3.up,
            character.normalColliderHeight - crouchHeight,
            ~LayerMask.GetMask("Player")
        );

        gravityVelocity.y += gravityValue * Time.deltaTime;
        grounded = character.controller.isGrounded;

        if (grounded && gravityVelocity.y < 0)
            gravityVelocity.y = 0f;

        currentVelocity = Vector3.Lerp(currentVelocity, velocity, character.velocityDampTime);
        character.MoveController(currentVelocity * Time.deltaTime * speedModifier + gravityVelocity * Time.deltaTime);

        if (velocity.magnitude > 0)
            character.transform.rotation = Quaternion.Slerp(character.transform.rotation, Quaternion.LookRotation(velocity), character.rotationDampTime);
    }
}