public class ForageStrategy : Strategy
{
  public override string FulfilledNeedName => "Hunger";

  public override Task GetRootTask(Agent agent)
  {
    return new ForageBerriesTask(agent);
  }
}
