/// <summary>
/// Need to keep the home warm: the household must have enough wood for the winter.
/// Villagers stock up in autumn, and go out again in winter only when the pile runs low.
/// Homeless villagers have no fire to feed: their way to get warm is the Shelter need.
/// </summary>
public class WarmthNeed : Need
{
  private readonly GameConfig config;

  public WarmthNeed(GameConfig gameConfig) : base(NeedPriority.Warmth)
  {
    config = gameConfig;
  }

  public override string Name => "Warmth";

  public override bool IsFulfilled(Agent agent)
  {
    if (!agent.HasHome())
      return true;

    GameCalendar calendar = TimeManager.Instance.Calendar;
    float needed = HeatingSystem.GetWoodNeededUntilSpring(config, calendar);
    if (needed <= 0f || HeatingSystem.IsHeatedByStore(agent.Village, needed))
      return true;

    if (calendar.Season == Season.Winter)
    {
      float lowPile = config.cold.heatingWoodPerWinter * config.cold.lowWoodPileDays / calendar.DaysPerSeason;
      // The margin avoids a trip for a single piece of wood in the last days
      needed = System.Math.Min(needed * 0.9f, lowPile);
    }

    return agent.homeBuilding.CountInhabitantsResource(ResourceType.Wood) >= needed;
  }
}
