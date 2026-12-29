/// <summary>
/// Turns the settings, written in hours, days and years, into amounts per simulation tick.
/// The only place that knows how both relate: change the length of a day or a year, and everything keeps its proportions.
/// TimeManager owns the running instance (TimeManager.Instance.Rates).
/// </summary>
public class SimulationRates
{
  private const float HoursPerDay = 24f;

  private readonly GameConfig config;

  public int TicksPerDay { get; private set; }
  public int TicksPerYear { get; private set; }

  /// <summary>Time awake in one day, for a villager who sleeps at home. Work is counted in these days.</summary>
  public float TicksPerWakingDay { get; private set; }

  public float WalkPerTick { get; private set; }

  public float FoodPerDay { get; private set; }
  public float HungerPerTick { get; private set; }
  /// <summary>Hunger that makes a villager look for a meal.</summary>
  public float HungryAt { get; private set; }

  public float EnergyLossPerTick { get; private set; }
  public float EnergyGainPerTickAtHome { get; private set; }
  public float EnergyGainPerTickOutside { get; private set; }

  public float WarmthLossPerTick { get; private set; }
  public float WarmthGainPerTick { get; private set; }

  public float BirthChancePerTick { get; private set; }
  public int LifespanTicks { get; private set; }

  public SimulationRates(GameConfig config)
  {
    this.config = config;
    Refresh();
  }

  /// <summary>Reads the settings again.</summary>
  public void Refresh()
  {
    GameConfig.AgentConfig agent = config.agent;
    TicksPerDay = config.calendar.ticksPerDay;
    TicksPerYear = TicksPerDay * config.calendar.daysPerSeason * GameCalendar.SeasonsPerYear;
    float ticksPerHour = TicksPerDay / HoursPerDay;

    // One round of waking and sleeping need not last exactly one day
    TicksPerWakingDay = TicksPerDay * agent.wakingHours / (agent.wakingHours + agent.sleepHours);
    float nightlyEnergy = agent.maxEnergy - agent.energyThreshold;
    EnergyLossPerTick = nightlyEnergy / (agent.wakingHours * ticksPerHour);
    EnergyGainPerTickAtHome = nightlyEnergy / (agent.sleepHours * ticksPerHour);
    EnergyGainPerTickOutside = nightlyEnergy / (agent.sleepHoursOutside * ticksPerHour);

    WalkPerTick = agent.tilesPerWakingDay / TicksPerWakingDay;

    HungerPerTick = agent.foodPerYear / TicksPerYear;
    FoodPerDay = HungerPerTick * TicksPerDay;
    HungryAt = FoodPerDay * agent.daysBetweenMeals;

    WarmthLossPerTick = config.cold.maxWarmth / (config.cold.daysToFreeze * TicksPerDay);
    WarmthGainPerTick = config.cold.maxWarmth / (config.cold.daysToWarmUp * TicksPerDay);

    BirthChancePerTick = agent.childrenPerYear / TicksPerYear;
    LifespanTicks = (int)(agent.lifespanYears * TicksPerYear);
  }

  /// <summary>Share of a job done in one tick.</summary>
  /// <param name="wakingDays">What the whole job takes one villager</param>
  public float GetWorkPerTick(float wakingDays) => 1f / (wakingDays * TicksPerWakingDay);

  /// <summary>Units one villager gathers per tick once on the spot.</summary>
  public float GetGatheringPerTick(ResourceType resourceType) => config.agent.GetGatheringPerWakingDay(resourceType) / TicksPerWakingDay;
}
