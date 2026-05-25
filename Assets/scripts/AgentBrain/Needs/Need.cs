public abstract class Need
{
  public abstract string Name { get; }
  public abstract int Priority { get; }  // Lower number = higher priority (0 is highest)

  // Returns true when the agent's need is currently satisfied
  public abstract bool IsFulfilled(Agent agent);
}
