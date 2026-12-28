public abstract class Need
{
  public abstract string Name { get; }
  // Set once here: redeclaring it in a subclass would hide it.
  public readonly NeedPriority Priority;

  protected Need(NeedPriority priority)
  {
    Priority = priority;
  }

  // Returns true when the agent's need is currently satisfied
  public abstract bool IsFulfilled(Agent agent);
}
