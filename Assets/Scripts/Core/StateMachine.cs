namespace AdventuresOfInertia.Core
{
    /// <summary>
    /// Reusable finite state machine managing single active state transitions.
    /// </summary>
    public sealed class StateMachine
    {
        public IState CurrentState { get; private set; }

        public void Initialize(IState initialState)
        {
            CurrentState = initialState;
            CurrentState?.Enter();
        }

        public void ChangeState(IState nextState)
        {
            if (nextState == null || ReferenceEquals(CurrentState, nextState))
                return;

            CurrentState?.Exit();
            CurrentState = nextState;
            CurrentState.Enter();
        }

        public void Tick(float deltaTime) => CurrentState?.Tick(deltaTime);

        public void FixedTick(float fixedDeltaTime) => CurrentState?.FixedTick(fixedDeltaTime);
    }
}
