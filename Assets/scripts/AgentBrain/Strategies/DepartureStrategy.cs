/// <summary>
/// Strategy for the Departure need: walk off the map.
/// </summary>
public class DepartureStrategy : Strategy
{
  public override string FulfilledNeedName => "Departure";

  public override Task GetRootTask(Agent agent, Need fulfilledNeed)
  {
    return new LeaveMapTask(agent, null, fulfilledNeed);
  }
}
