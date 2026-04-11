using UnityEngine;

// Full 3D flight state - camera-relative horizontal movement with E/Q for vertical.
// Supports boost (Shift), body tilt/roll based on velocity, and a barrel roll
// triggered by double-tapping A or D during boost.
public class FlyingState : State
{
    // Configurable from FlyAbilityData via Character.SetFlightConfig()
    public float ascendSpeed = 5f;
    public float descendSpeed = 5f;

    private float verticalVelocity;
    private Vector3 facingDirection;
    private Vector3 currentVelocity;
    private Vector3 cVelocity;
    private bool grounded;
    private bool isFastFlying;
    private bool wasFastFlying;
    private bool quickLand;
    private bool cancelledFlight;
    private GameObject activeVFX;
    public float currentTilt { get; private set; }
    private float tiltVelocity;
    public float currentRoll { get; private set; }
    private float rollVelocity;

    private bool  isBarrelRolling;
    private float barrelRollTimer;
    private float barrelRollDirection;
    private float lastRightTapTime;
    private float lastLeftTapTime;
    private float prevInputX;

    // Tilt / roll settings
    private const float boostTiltAngle     = 60f;
    private const float normalTiltAngle    = 30f;
    private const float tiltSmoothTime     = 0.25f;
    private const float rollAngle               = 60f;   // bank degrees when holding A/D during boost
    private const float doubleTapWindow        = 0.35f; // seconds between taps to trigger barrel roll
    private const float barrelRollAngularSpeed = 50f;   // degrees/s per unit of flyBoostSpeed
    private float activeBRDuration;                     // computed from boost speed when roll starts

    public FlyingState(Character _character, StateMachine _stateMachine) : base(_character, _stateMachine)
    {
        character = _character;
        stateMachine = _stateMachine;
    }

    public void CancelFlight()
    {
        // Already descending (via ability cancel or quick-land) — re-enable flight on a second press
        if (cancelledFlight || quickLand)
        {
            cancelledFlight = false;
            quickLand = false;
            verticalVelocity = 0f;
            return;
        }

        if (grounded && currentVelocity.y <= 0f)
        {
            stateMachine.ChangeState(character.flyLanding);
            return;
        }
        cancelledFlight = true;
    }

    public override void Enter()
    {
        base.Enter();

        character.isFlying = true;
        character.animator.SetBool("isFlying", true);
        character.animator.SetTrigger("enterFlight");

        gravityVelocity = Vector3.zero;
        verticalVelocity = character.flyLaunchSpeed;
        currentVelocity = Vector3.zero;
        cVelocity = Vector3.zero;
        input = Vector2.zero;
        isFastFlying = false;
        wasFastFlying = false;
        quickLand = false;
        cancelledFlight = false;
        grounded = false;
        currentTilt         = 0f;
        tiltVelocity        = 0f;
        currentRoll         = 0f;
        rollVelocity        = 0f;
        isBarrelRolling     = false;
        barrelRollTimer     = 0f;
        barrelRollDirection = 1f;
        lastRightTapTime    = -1f;
        lastLeftTapTime     = -1f;
        prevInputX          = 0f;

        facingDirection = character.transform.forward;
        facingDirection.y = 0f;
        if (facingDirection.sqrMagnitude < 0.01f) facingDirection = Vector3.forward;
        facingDirection.Normalize();

        // Start looping flight sound
        character.StartFlightSound();

        // Spawn flight aura VFX parented to player
        if (character.flyVFX != null)
        {
            activeVFX = Object.Instantiate(character.flyVFX, character.transform.position, character.transform.rotation);
            activeVFX.transform.SetParent(character.transform);
        }
    }

    public override void HandleInput()
    {
        base.HandleInput();

        if (cancelledFlight)
        {
            input = Vector2.zero;
            verticalVelocity = -descendSpeed * 2f;
            return;
        }

        input = moveAction.ReadValue<Vector2>();

        // Vertical movement: E = ascend, Q = descend (stacks on top of camera direction)
        if (flyAscendAction.IsPressed())
            verticalVelocity = ascendSpeed;
        else if (flyDescendAction.IsPressed())
            verticalVelocity = -descendSpeed;
        else
            verticalVelocity = 0f;

        // Quick land: Space triggers descent to ground
        if (jumpAction.triggered)
            quickLand = true;
    }

    public override void LogicUpdate()
    {
        base.LogicUpdate();

        // Quick land: force descent
        if (quickLand)
        {
            verticalVelocity = -descendSpeed * 10f;
        }

        if (!cancelledFlight)
        {
            // Fast flying: Shift + moving (gated: stamina must not be exhausted)
            isFastFlying = sprintAction.IsPressed() && input.magnitude > 0 && !character.healthSystem.IsStaminaExhausted();

            if (isFastFlying)
            {
                bool hasStamina = character.healthSystem.TryUseStamina(character.flyBoostStaminaDrain * Time.deltaTime);
                if (!hasStamina)
                    isFastFlying = false;
            }

            // Sonic boom on entering fast fly
            if (isFastFlying && !wasFastFlying)
                character.PlaySonicBoom();
            wasFastFlying = isFastFlying;
        }
        else
        {
            isFastFlying = false;
        }

        // speed is always 0-1; isBoostFlying switches which blend tree is active
        float animSpeed = input.magnitude;
        character.animator.SetFloat("speed", animSpeed, character.speedDampTime, Time.deltaTime);
        character.animator.SetBool("isBoostFlying", isFastFlying);

        // Stamina regen when not fast flying
        if (!isFastFlying && !character.healthSystem.IsStaminaFull())
            character.healthSystem.RegenerateStamina(character.staminaRegenRate * Time.deltaTime);

        // Double-tap A/D during boost triggers a barrel roll
        if (isFastFlying && !isBarrelRolling)
        {
            bool rightJustPressed = input.x >  0.5f && prevInputX <=  0.5f;
            bool leftJustPressed  = input.x < -0.5f && prevInputX >= -0.5f;

            if (rightJustPressed)
            {
                if (Time.time - lastRightTapTime < doubleTapWindow)
                {
                    isBarrelRolling     = true;
                    barrelRollTimer     = 0f;
                    barrelRollDirection = -1f;
                    activeBRDuration    = Mathf.Max(0.2f, 360f / (barrelRollAngularSpeed * character.flyBoostSpeed));
                }
                lastRightTapTime = Time.time;
            }
            if (leftJustPressed)
            {
                if (Time.time - lastLeftTapTime < doubleTapWindow)
                {
                    isBarrelRolling     = true;
                    barrelRollTimer     = 0f;
                    barrelRollDirection = 1f;
                    activeBRDuration    = Mathf.Max(0.2f, 360f / (barrelRollAngularSpeed * character.flyBoostSpeed));
                }
                lastLeftTapTime = Time.time;
            }
        }
        prevInputX = input.x;

        // Auto-land when touching ground while descending
        if (grounded && currentVelocity.y <= 0f)
        {
            stateMachine.ChangeState(character.flyLanding);
            return;
        }
    }

    public override void PhysicsUpdate(float speedModifier)
    {
        base.PhysicsUpdate(speedModifier);

        float moveSpeed = isFastFlying ? character.flyBoostSpeed : character.flyFlightSpeed;

        // Full 3D camera-relative movement
        velocity = input.x * character.cameraTransform.right.normalized
                 + input.y * character.cameraTransform.forward.normalized;
        velocity *= moveSpeed;
        velocity.y += verticalVelocity; 

        currentVelocity = Vector3.SmoothDamp(currentVelocity, velocity, ref cVelocity, character.velocityDampTime);

        Vector3 move = currentVelocity * speedModifier * Time.deltaTime;
        character.MoveController(move);

        Vector3 horizontalVel = new Vector3(currentVelocity.x, 0f, currentVelocity.z);
        if (horizontalVel.sqrMagnitude > 0.01f)
            facingDirection = horizontalVel.normalized;

        character.transform.rotation = Quaternion.Slerp(
            character.transform.rotation,
            Quaternion.LookRotation(facingDirection),
            character.rotationDampTime);

        // so tilt responds immediately when input changes direction
        float targetTilt = 0f;
        bool hasMovement = input.magnitude > 0.05f;

        if (hasMovement)
        {
            float maxTilt = isFastFlying ? boostTiltAngle : normalTiltAngle;
            float normalizedVertical = moveSpeed > 0.01f ? velocity.y / moveSpeed : 0f;
            targetTilt = Mathf.Clamp(normalizedVertical, -1f, 1f) * maxTilt;
        }

        currentTilt = Mathf.SmoothDamp(currentTilt, targetTilt, ref tiltVelocity, tiltSmoothTime);

        // Body roll: barrel roll on double-tap, or gentle bank on A/D during boost
        if (isBarrelRolling)
        {
            barrelRollTimer += Time.deltaTime;
            float t = Mathf.Clamp01(barrelRollTimer / activeBRDuration);
            currentRoll = barrelRollDirection * Mathf.SmoothStep(0f, 360f, t);
            if (t >= 1f)
            {
                isBarrelRolling = false;
                currentRoll     = 0f;
                rollVelocity    = 0f;
            }
        }
        else
        {
            float targetRoll = (isFastFlying && hasMovement) ? input.x * rollAngle : 0f;
            currentRoll = Mathf.SmoothDamp(currentRoll, targetRoll, ref rollVelocity, tiltSmoothTime);
        }

        // Prevents trees, walls, and vertical objects from triggering landing
        grounded = character.controller.isGrounded && character.lastCollisionNormal.y > 0.7f;
    }

    public override void Exit()
    {
        base.Exit();

        character.isFlying = false;
        character.animator.SetBool("isFlying", false);
        character.animator.SetBool("isBoostFlying", false);

        // Snap rotation back to clean horizontal facing
        character.transform.rotation = Quaternion.LookRotation(facingDirection);

        // Reset model tilt and roll pivot offset
        if (character.modelRoot != null)
        {
            character.modelRoot.localRotation = Quaternion.identity;
            character.modelRoot.localPosition = Vector3.zero;
        }

        // Stop flight loop sound
        character.StopFlightSound();

        // Destroy flight aura VFX
        if (activeVFX != null)
        {
            Object.Destroy(activeVFX);
            activeVFX = null;
        }

        character.playerVelocity = new Vector3(currentVelocity.x, 0, currentVelocity.z);
    }
}
