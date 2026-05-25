public abstract class Strategy
{
  // The name of the Need this strategy addresses — must match Need.Name exactly
  public abstract string FulfilledNeedName { get; }
  public abstract Task GetRootTask(Agent agent, Need fulfilledNeed);
}

public class SedentaryStrategy : Strategy
{
  public override string FulfilledNeedName => "Shelter";

  public override Task GetRootTask(Agent agent, Need fulfilledNeed)
  {
    return new BuildHouseTask(agent, null, fulfilledNeed);
  }
}