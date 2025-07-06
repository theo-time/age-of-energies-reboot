public abstract class AgentAction
{
  public abstract bool CanExecute(Agent agent);
  public abstract void Execute(Agent agent);
  public virtual bool IsComplete { get; protected set; } = false;
}
