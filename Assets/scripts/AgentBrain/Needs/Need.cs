public abstract class Need
{
  public abstract string Name { get; }

  // Returns true when the agent's need is currently satisfied
  public abstract bool IsFulfilled(Agent agent);
}
