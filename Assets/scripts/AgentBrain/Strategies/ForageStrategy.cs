public class ForageStrategy : Strategy
{
  public override string FulfilledNeedName => "Hunger";

  public override Task GetRootTask(Agent agent, Need fulfilledNeed)
  {
    return new ForageBerriesTask(agent, null, fulfilledNeed);
  }
}
