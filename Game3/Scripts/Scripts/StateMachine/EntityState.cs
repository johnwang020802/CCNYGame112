/// <summary>
/// Generic base class for a state that only needs a reference to its StateMachine.
/// (PlayerState and EnemyState are the versions actually used; this is a simple
/// starting point for any new kind of state.)
/// </summary>
public abstract class EntityState
{
    // The machine that owns this state, used to switch to other states
    protected StateMachine stateMachine;

    public EntityState(StateMachine stateMachine)
    {
        this.stateMachine = stateMachine;
    }

    // Override whichever of these the state needs; they do nothing by default
    public virtual void Enter() { }
    public virtual void Update() { }
    public virtual void Exit() { }
}
