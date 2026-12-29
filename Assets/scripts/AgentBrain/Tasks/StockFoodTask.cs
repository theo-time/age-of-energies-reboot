/// <summary>
/// Gathers berries until the villager carries enough for the winter. Gives up for a few days when there are none around,
/// so that nobody wears themselves out looking for more.
/// </summary>
public class StockFoodTask : GatherBerriesTask
{
  public override TaskName name => TaskName.StockFood;

  private int? searchingSinceAge;
  private bool hasGivenUp;

  public StockFoodTask(Agent agent, TaskContext context = null, Need fulfilledNeed = null) : base(agent, context, fulfilledNeed)
  {
  }

  protected override void Perform()
  {
    if (GatherBerries() != SearchResult.Exploring)
    {
      searchingSinceAge = null;
      return;
    }

    searchingSinceAge ??= agent.age;
    GameCalendar calendar = TimeManager.Instance.Calendar;
    if (agent.age - searchingSinceAge.Value < agent.Brain.Config.village.reserveSearchDays * calendar.TicksPerDay)
      return;

    hasGivenUp = true;
    agent.nextStockingDay = calendar.Day + agent.Brain.Config.village.reserveRetryDays;
  }

  protected override bool CheckIfComplete()
  {
    return hasGivenUp || agent.resources.GetAmount(ResourceType.Berries) >= FoodReserveNeed.GetReserve(agent, agent.Brain.Config);
  }
}
