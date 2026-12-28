/// <summary>
/// Strategy for the Job need: take a free place if the agent has none, then work there.
/// </summary>
public class JobStrategy : Strategy
{
  public override string FulfilledNeedName => "Job";

  public override Task GetRootTask(Agent agent, Need fulfilledNeed)
  {
    if (!agent.HasWorkplace())
      agent.Village.Works.GetClosestHiring(agent).AddWorker(agent);
    return new WorkAtWorkplaceTask(agent, null, fulfilledNeed);
  }
}
