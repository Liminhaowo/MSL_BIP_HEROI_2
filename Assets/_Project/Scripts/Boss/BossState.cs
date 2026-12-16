public abstract class BossState : IState
{
    protected readonly BossController Boss;
    protected float time;

    protected BossState(BossController boss)
    {
        Boss = boss;
    }

    public virtual void Enter()
    {
        time = 0f;
    }

    public void Tick()
    {
        time += UnityEngine.Time.deltaTime;
        OnTick();
    }

    public virtual void Exit()
    {
    }

    protected abstract void OnTick();

    protected void Go(IState nextState)
    {
        Boss.ChangeState(nextState);
    }

    protected void ChaseAfter(float seconds)
    {
        if (time >= seconds)
            Go(new ChaseState(Boss));
    }
}
