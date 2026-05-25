/// <summary>
/// Strategy for fulfilling the Rest need.
/// Creates a RestTask that makes the agent stop and recover energy.
/// </summary>
public class RestStrategy : Strategy
{
  public override string FulfilledNeedName => "Rest";

  public override Task GetRootTask(Agent agent, Need fulfilledNeed)
  {
    return new RestTask(agent, null, fulfilledNeed);
  }
}
