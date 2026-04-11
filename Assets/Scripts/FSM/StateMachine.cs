// Generic FSM - each state handles its own input, logic, and physics.
// Transitions are initiated by the states themselves, not from here.
public class StateMachine
{
    public State currentState;

    public void Initialize(State startingState)
    {
        currentState = startingState;
        startingState.Enter();
    }
 
    public void ChangeState(State newState)
    {
        currentState.Exit();
 
        currentState = newState;
        newState.Enter();
    }
 
    
}