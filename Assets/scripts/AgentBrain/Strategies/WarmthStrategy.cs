/// <summary>
/// Strategy for the Warmth need: gather heating wood for the household.
/// </summary>
public class WarmthStrategy : Strategy
{
  public override string FulfilledNeedName => "Warmth";

  public override Task GetRootTask(Agent agent, Need fulfilledNeed)
  {
    return new GatherHeatingWoodTask(agent, null, fulfilledNeed);
  }
}
