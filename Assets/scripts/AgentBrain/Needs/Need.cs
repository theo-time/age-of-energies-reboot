public abstract class Need
{
  public abstract string Name { get; }
  public int _priority;

  // Returns true when the agent's need is currently satisfied
  public abstract bool IsFulfilled(Agent agent);
}
