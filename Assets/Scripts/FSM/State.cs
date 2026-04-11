using UnityEngine;
using UnityEngine.InputSystem;
 
// Base class for all player movement states.
// Every state gets references to all input actions so subclasses don't have to repeat lookups.
public class State
{
    public Character character;
    public StateMachine stateMachine;
 
    protected Vector3 gravityVelocity;
    protected Vector3 velocity;
    protected Vector2 input;
 
    public InputAction moveAction;
    public InputAction lookAction;
    public InputAction jumpAction;
    public InputAction crouchAction;
    public InputAction sprintAction;
    public InputAction drawWeaponAction;
    public InputAction attackAction;
    public InputAction rangedAttackAction;
    public InputAction chargeManaAction;
    public InputAction flyAscendAction;
    public InputAction flyDescendAction;

    public State(Character _character, StateMachine _stateMachine)
    {
        character = _character;
        stateMachine = _stateMachine;

        moveAction = character.playerInput.actions["Move"];
        lookAction = character.playerInput.actions["Look"];
        jumpAction = character.playerInput.actions["Jump"];
        crouchAction = character.playerInput.actions["Crouch"];
        sprintAction = character.playerInput.actions["Sprint"];
        drawWeaponAction = character.playerInput.actions["DrawWeapon"];
        attackAction = character.playerInput.actions["Attack"];
        rangedAttackAction = character.playerInput.actions["RangedAttack"];
        chargeManaAction = character.playerInput.actions["ChargeMana"];
        flyAscendAction = character.playerInput.actions["FlyAscend"];
        flyDescendAction = character.playerInput.actions["FlyDescend"];
    }
 
    public virtual void Enter()
    {
    }
 
    public virtual void HandleInput()
    {
    }
 
    public virtual void LogicUpdate()
    {
    }
 
    public virtual void PhysicsUpdate(float speedModifier)
    {
    }
 
    public virtual void Exit()
    {
    }
}