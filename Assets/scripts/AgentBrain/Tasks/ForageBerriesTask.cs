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
    if (!IsFed())
    {
      if (EatAction.EatOwnFood(agent) == 0)
        EatAction.EatFromStore(agent, isNeedy: false);
      if (IsFed() && !CanHarvestHere())
        return;
    }

    // Once fed, this is for the road: see CheckIfComplete
    bool hasBerriesInSight = GatherBerries() == SearchResult.InSight;
    if (!IsFed() && !hasBerriesInSight && agent.hunger >= agent.StoreMealHungerThreshold)
      EatAction.EatFromStore(agent, isNeedy: true);
  }

  protected override bool CheckIfComplete()
  {
    return IsFed() && (HasProvisions() || !CanHarvestHere());
  }

  private bool IsFed() => agent.hunger < agent.HungerThreshold;

  private bool HasProvisions()
  {
    float needed = agent.Brain.Config.agent.provisionDays * agent.Rates.FoodPerDay;
    return agent.resources.GetAmount(ResourceType.Berries) >= needed;
  }
}
