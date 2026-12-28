/// <summary>
/// Need to do one's share at a village workplace: the agent's own, or one that is looking for workers.
/// </summary>
public class JobNeed : Need
{
  public JobNeed() : base(4) { }  // After the personal needs, before PublicWork: a job is a commitment

  public override string Name => "Job";

  public override bool IsFulfilled(Agent agent)
  {
    if (agent.HasWorkplace())
      return !agent.workplace.HasWorkFor(agent);
    return !agent.Village.Works.IsAnyoneHiring();
  }
}
