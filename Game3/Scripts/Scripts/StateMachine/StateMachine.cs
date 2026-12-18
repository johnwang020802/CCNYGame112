/// <summary>
/// A tiny finite state machine. It keeps track of the current state and makes sure
/// Exit() runs on the old state and Enter() runs on the new one whenever it changes.
/// The player and every monster each own one of these.
/// </summary>
public class StateMachine
{
    // The state that is running right now
    public IState CurrentState { get; private set; }

    // Start the machine in its first state (call once, e.g. from Start())
    public void Initialize(IState startingState)
    {
        CurrentState = startingState;
        CurrentState?.Enter();
    }

    // Leave the current state and enter a new one
    public void ChangeState(IState newState)
    {
        CurrentState?.Exit();
        CurrentState = newState;
        CurrentState?.Enter();
    }

    // Call every frame (from the owner's Update) to run the current state's logic
    public void Update()
    {
        CurrentState?.Update();
    }
}
