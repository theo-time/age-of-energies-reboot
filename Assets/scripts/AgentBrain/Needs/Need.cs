public abstract class Need
{
  public abstract string Name { get; }
  // Lower number = higher priority (0 is highest). Set once here: redeclaring it in a subclass would hide it.
  public readonly int _priority;

  protected Need(int priority)
  {
    _priority = priority;
  }

  // Returns true when the agent's need is currently satisfied
  public abstract bool IsFulfilled(Agent agent);
}
