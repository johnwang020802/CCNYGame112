/// <summary>
/// One state in a finite state machine (e.g. Idle, Patrol, Chase, Jump).
/// The StateMachine calls these three methods as states change.
/// </summary>
public interface IState
{
    // Called once when the machine switches INTO this state (set up animations, timers, etc.)
    void Enter();

    // Called every frame while this state is active (decide what to do / when to switch)
    void Update();

    // Called once when the machine switches OUT of this state (clean up)
    void Exit();
}
