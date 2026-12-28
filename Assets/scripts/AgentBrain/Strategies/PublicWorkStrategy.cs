/// <summary>
/// Strategy for the PublicWork need: build on the closest open site of the village.
/// </summary>
public class PublicWorkStrategy : Strategy
{
  public override string FulfilledNeedName => "PublicWork";

  public override Task GetRootTask(Agent agent, Need fulfilledNeed)
  {
    return new ConstructBuildingTask(agent, agent.Village.Works.GetClosestSite(agent), null, fulfilledNeed);
  }
}
