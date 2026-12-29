/// <summary>
/// Gets something to eat: own food first, then the common store if everybody lives from it, then the berries around,
/// and in the last resort the common store again if it feeds the needy.
/// Before leaving the bushes, takes food for the road: otherwise every trip for wood would be cut short by the next meal.
/// </summary>
public class ForageBerriesTask : GatherBerriesTask
{
  public override TaskName name => TaskName.ForageBerries;

  public ForageBerriesTask(Agent agent, TaskContext context = null, Need fulfilledNeed = null) : base(agent, context, fulfilledNeed)
  {
  }

  protected override void Perform()
  {
    if (IsFed())
    {
      GatherBerries(); // For the road, see CheckIfComplete
      return;
    }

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

    bool hasBerriesInSight = GatherBerries() == SearchResult.InSight;
    if (!hasBerriesInSight && agent.hunger >= agent.StoreMealHungerThreshold)
      EatAction.EatFromStore(agent, isNeedy: true);
  }

  protected override bool CheckIfComplete()
  {
    return IsFed() && (HasProvisions() || !CanHarvest(agent.currentTile));
  }

  private bool IsFed() => agent.hunger < agent.HungerThreshold;

  private bool HasProvisions()
  {
    GameConfig config = agent.Brain.Config;
    float needed = config.agent.provisionDays * config.calendar.ticksPerDay * config.agent.hungerIncreasePerTick;
    return agent.resources.GetAmount(ResourceType.Berries) >= needed;
  }
}
