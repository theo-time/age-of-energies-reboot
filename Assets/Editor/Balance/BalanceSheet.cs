using System;
using System.Collections.Generic;

/// <summary>
/// What the settings mean together, without playing: durations side by side, how an average villager could spend a year,
/// and the rules that keep them coherent. Tests check the same rules.
/// </summary>
public class BalanceSheet
{
  public readonly struct Line
  {
    public readonly string Name, Value;
    public Line(string name, string value) { Name = name; Value = value; }
  }

  public readonly struct Rule
  {
    public readonly string Name, Detail;
    public readonly bool IsKept;
    public Rule(string name, bool isKept, string detail) { Name = name; IsKept = isKept; Detail = detail; }
  }

  // An ordinary place to live, and one far from everything
  private const float UsualTrip = 10f;
  private const float LongTrip = 20f;

  // Time for what the sheet does not count: looking for resources, talking, detours, bad luck
  private const float LargestShareOfTime = 0.75f;

  public readonly List<Line> Durations = new List<Line>();
  /// <summary>Shares of the waking time of a year.</summary>
  public readonly List<Line> Budget = new List<Line>();
  public readonly List<Rule> Rules = new List<Rule>();

  private readonly GameConfig config;
  private readonly SimulationRates rates;
  private readonly BuildingData house;

  public BalanceSheet(GameConfig config)
  {
    this.config = config;
    rates = new SimulationRates(config);
    house = config.buildings.house;
    AddDurations();
    AddRules();
  }

  private float DaysPerSeason => config.calendar.daysPerSeason;
  private float DaysPerYear => DaysPerSeason * GameCalendar.SeasonsPerYear;

  // All in waking days of one villager
  private float Walk(float tiles) => tiles / config.agent.tilesPerWakingDay;
  private float Gather(ResourceType resourceType, float kept) => Gross(kept) / config.agent.GetGatheringPerWakingDay(resourceType);
  private float Gross(float kept) => kept / (1f - config.village.startingTaxRate);

  private float FoodWork(float days)
  {
    float daysPerTrip = config.agent.daysBetweenMeals + config.agent.provisionDays;
    return Gather(ResourceType.Berries, rates.FoodPerDay * days) + days / daysPerTrip * Walk(2f * UsualTrip);
  }

  private float HeatingWork => WoodWork(config.cold.heatingWoodPerWinter);
  private float HouseWork => WoodWork(house.GetCost(ResourceType.Wood)) + house.WorkDays;

  // Trees stand together: a trip there and back, then one step from each tree to the next
  private float WoodWork(float wood) =>
    Gather(ResourceType.Wood, wood) + Walk(2f * UsualTrip + Gross(wood) / config.environment.woodAmount);

  private void AddDurations()
  {
    GameConfig.AgentConfig agent = config.agent;
    Add("Day", $"{rates.TicksPerDay} ticks, {rates.TicksPerDay / 60f:0} s at normal speed");
    Add("Year", $"{DaysPerYear:0} days, {rates.TicksPerYear / 3600f:0} min at normal speed");
    Add("Awake, then asleep", $"{agent.wakingHours:0.#} h, {agent.sleepHours:0.#} h ({agent.sleepHoursOutside:0.#} h without a home)");
    Add("From tired to collapsing", $"{HoursBeforeCollapse:0.#} h");
    Add("Between two meals", $"{agent.daysBetweenMeals:0.#} days");
    Add("Without food until death", $"{DaysToStarve:0.#} days");
    Add("Without a fire until death", $"{config.cold.daysToFreeze:0.#} days");
    Add("Walking", $"{agent.tilesPerWakingDay:0.#} tiles in a waking day");
    Add("Crossing the map", $"{Walk(config.environment.gridWidth):0.#} waking days");
    Add("Picking 50 berries", $"{Share(50f / agent.GetGatheringPerWakingDay(ResourceType.Berries))} of a waking day");
    Add("Chopping 50 wood", $"{Share(50f / agent.GetGatheringPerWakingDay(ResourceType.Wood))} of a waking day");
    Add("Wood for a house, trips included", $"{Share(WoodWork(house.GetCost(ResourceType.Wood)))} of a waking day");
    Add("Building a house", $"{Share(house.WorkDays)} of a waking day");
    Add("Heating wood for a winter", $"{Share(HeatingWork)} of a waking day");
    Add("Work on a farm, each year", $"{config.farm.workDaysPerWorker:0.#} waking days per worker");
    Add("Chance to grow back", $"every {DaysPerYear / config.environment.regrowthChecksPerYear:0.#} days");
  }

  private float HoursBeforeCollapse => config.agent.energyThreshold / (rates.EnergyLossPerTick * rates.TicksPerDay) * 24f;
  private float DaysToStarve => config.agent.maxHunger / rates.FoodPerDay;

  private void AddRules()
  {
    GameConfig.AgentConfig agent = config.agent;

    float food = FoodWork(DaysPerYear) / DaysPerYear;
    float heating = HeatingWork / DaysPerYear;
    float farm = config.farm.workDaysPerWorker / DaysPerYear;
    Budget.Add(new Line("Food", Share(food)));
    Budget.Add(new Line("Heating wood, living alone", Share(heating)));
    Budget.Add(new Line("Farm work, for its workers", Share(farm)));
    Budget.Add(new Line("Left for houses, public works and the unexpected", Share(1f - food - heating - farm)));
    Check("A year of work fits in a year", food + heating + farm, LargestShareOfTime, "of waking time for a farm worker living alone");

    float beforeWinter = DaysPerSeason * 3f;
    float firstYear = FoodWork(beforeWinter + config.village.foodReserveDays) + HouseWork + HeatingWork;
    Check("The first villagers can be ready for the first winter", firstYear / beforeWinter, LargestShareOfTime,
      "of the time before winter for a house, wood, food and a reserve");

    float round = agent.wakingHours + agent.sleepHours;
    Rules.Add(new Rule("Villagers sleep about once a day", round >= 20f && round <= 28f, $"one round of waking and sleeping takes {round:0.#} h"));

    Check("A long trip and back fits in a day", Walk(2f * LongTrip), LargestShareOfTime, $"of a waking day to walk {LongTrip:0} tiles and back");

    float wayHome = Walk(LongTrip) * rates.TicksPerWakingDay / rates.TicksPerDay * 24f;
    Rules.Add(new Rule("Tired villagers can reach home before they collapse", wayHome < HoursBeforeCollapse,
      $"{wayHome:0.#} h to walk {LongTrip:0} tiles, {HoursBeforeCollapse:0.#} h left"));

    float hungryDays = DaysToStarve - agent.daysBetweenMeals;
    float searchDays = Walk(2f * LongTrip) + 1f;
    Rules.Add(new Rule("Hungry villagers have time to find food far away", hungryDays > searchDays,
      $"{hungryDays:0.#} days from hunger to death, {searchDays:0.#} for a long trip and a night"));

    Rules.Add(new Rule("The food reserve covers the winter", config.village.foodReserveDays >= DaysPerSeason,
      $"{config.village.foodReserveDays} days put aside, {DaysPerSeason:0} days of winter"));

    Rules.Add(new Rule("Somebody homeless can build a house before freezing", HouseWork < config.cold.daysToFreeze,
      $"{HouseWork:0.#} days of work, {config.cold.daysToFreeze:0.#} days to live"));

    Check("Farm work fits in spring and summer", config.farm.workDaysPerWorker / (DaysPerSeason * 2f), 0.5f, "of the waking time of these seasons");

    float step = rates.WalkPerTick * agent.brainTickRate;
    Rules.Add(new Rule("Villagers think often enough not to walk past their target", step <= 0.5f, $"{step:0.##} tiles between two thoughts"));
  }

  private void Add(string name, string value) => Durations.Add(new Line(name, value));

  private void Check(string name, float share, float limit, string detail)
  {
    Rules.Add(new Rule(name, share <= limit, $"{Share(share)} {detail}, {Share(limit)} at most"));
  }

  private static string Share(float share) => $"{share * 100f:0}%";
}
