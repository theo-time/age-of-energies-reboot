/// <summary>
/// Gets something to eat: own food first, then the common store if everybody lives from it, then the berries around,
/// and in the last resort the common store again if it feeds the needy.
/// </summary>
public class ForageBerriesTask : GatherBerriesTask
{
  public override TaskName name => TaskName.ForageBerries;

  public ForageBerriesTask(Agent agent, TaskContext context = null, Need fulfilledNeed = null) : base(agent, context, fulfilledNeed)
  {
  }

  protected override void Perform()
  {
    if (agent.hunger > 0 && EatAction.EatOwnFood(agent) > 0)
    {
      agent.stopMoving();
      return;
    }

    if (EatAction.EatFromStore(agent, isNeedy: false) > 0)
    {
      agent.stopMoving();
      return;
    }

    bool foundBerries = GatherBerries();
    if (!foundBerries && agent.hunger >= agent.StoreMealHungerThreshold)
      EatAction.EatFromStore(agent, isNeedy: true);
  }

  protected override bool CheckIfComplete()
  {
    // Task completes when hunger is satisfied (below need threshold)
    return agent.hunger < agent.HungerThreshold;
  }
}
