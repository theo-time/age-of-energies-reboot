using System.Collections.Generic;
using System.Linq;

/// <summary>
/// Takes notes while a run goes on: who lives, who dies of what, and what villagers really do with their time.
///</summary>
public class BalanceWatch
{
  private readonly BalanceResult result;
  private readonly Dictionary<string, int> activities = new Dictionary<string, int>();
  private readonly System.Diagnostics.Stopwatch clock = new System.Diagnostics.Stopwatch();

  private readonly int samplesPerDay;
  private int seasonsSeen;
  private int most;
  private long samples, walking, homeless;
  private double hunger, energy, loyalty;

  public BalanceWatch(string map, SettingChange change, int samplesPerDay)
  {
    this.samplesPerDay = samplesPerDay;
    result = new BalanceResult { map = map, change = change };
    result.villagersBySeason.Add(Population.Instance.populationSize);
  }

  /// <summary>Lets time go by, and measures how long the computer needs for it.</summary>
  public void Play(int ticks)
  {
    clock.Start();
    TimeManager.Instance.RunTicks(ticks);
    clock.Stop();
    Sample();
  }

  /// <summary>Looks at every villager once.</summary>
  private void Sample()
  {
    List<Agent> villagers = Population.Instance.GetAgents();
    foreach (Agent villager in villagers)
    {
      samples++;
      hunger += villager.hunger;
      energy += villager.energy;
      loyalty += villager.Loyalty.Value;
      if (villager.IsMoving)
        walking++;
      if (!villager.HasHome())
        homeless++;

      string activity = villager.isResting ? "Rest" : StatisticsManager.GetActivity(villager);
      activities.TryGetValue(activity, out int count);
      activities[activity] = count + 1;
    }

    most = System.Math.Max(most, villagers.Count);
    GameCalendar calendar = TimeManager.Instance.Calendar;
    int season = calendar.Day / calendar.DaysPerSeason;
    if (season > seasonsSeen)
    {
      seasonsSeen = season;
      result.villagersBySeason.Add(villagers.Count);
    }
  }

  public BalanceResult Finish()
  {
    Population population = Population.Instance;
    Production production = Village.Instance.Production;
    TimeManager time = TimeManager.Instance;
    double villagerYears = (double)samples / samplesPerDay / time.Calendar.DaysPerYear;

    result.Set("Villagers at the end", population.populationSize);
    result.Set("Villagers at most", most);
    result.Set("Births", population.births);
    result.Set("Departures", population.departedAgents);
    foreach (var cause in population.causesOfDeathCount.OrderByDescending(cause => cause.Value))
      result.Set($"Deaths: {cause.Key}", cause.Value);

    result.Set("Collapses", population.collapses);
    result.Set("Hunger, average", (float)(hunger / samples));
    result.Set("Energy, average", (float)(energy / samples));
    result.Set("Loyalty, average", (float)(loyalty / samples));
    result.Set("Homeless, % of time", Percent(homeless));
    result.Set("Food gathered per villager and year", (float)(production.GetTotal(ResourceType.Berries) / villagerYears));
    result.Set("Wood gathered per villager and year", (float)(production.GetTotal(ResourceType.Wood) / villagerYears));
    result.Set("Forest left, %", GetForestLeft());
    result.Set("Walking, % of time", Percent(walking));
    foreach (var activity in activities.OrderByDescending(activity => activity.Value))
      result.Set($"Time: {activity.Key}, %", Percent(activity.Value));
    result.Set("Computing, ms per villager and year", (float)(clock.Elapsed.TotalMilliseconds / villagerYears));
    return result;
  }

  private float Percent(long count) => samples > 0 ? 100f * count / samples : 0f;

  private static float GetForestLeft()
  {
    IReadOnlyList<float> wood = StatisticsManager.Instance.History.Get(VillageMetric.WoodOnLand);
    return wood[wood.Count - 1];
  }
}
