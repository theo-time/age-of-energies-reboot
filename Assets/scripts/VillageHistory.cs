using System;
using System.Collections.Generic;

public enum VillageMetric
{
  Villagers,
  RecentBirths,   // Over the last PopulationWindow days
  RecentLosses,   // Deaths and departures, same window
  Energy,         // 0 to 100, average
  Health,         // 0 to 100, average
  Homeless,       // % of villagers
  FoodPerDay,     // Average over the last ProductionWindow days
  WoodPerDay,
  FoodStored,
  WoodStored,
  FoodOnLand,     // % of what was there on the first day
  WoodOnLand
}

/// <summary>State of a village on one day. The totals are counted since the start of the game.</summary>
public struct VillageDay
{
  public int Villagers;
  public int TotalBirths, TotalLosses;
  public float Energy01, Health01, Homeless01;
  public int TotalFoodProduced, TotalWoodProduced;
  public int FoodStored, WoodStored;
  public int FoodOnLand, WoodOnLand;
}

/// <summary>
/// One value per day and per metric, for the whole game. Plain class: StatisticsManager records the days.
/// </summary>
public class VillageHistory
{
  /// <summary>Days over which births and losses are counted: one season.</summary>
  public readonly int PopulationWindow;
  /// <summary>Days over which the production is averaged.</summary>
  public readonly int ProductionWindow;

  private readonly List<VillageDay> days = new List<VillageDay>();
  private readonly Dictionary<VillageMetric, List<float>> values = new Dictionary<VillageMetric, List<float>>();

  public int DayCount => days.Count;

  public VillageHistory(int daysPerSeason)
  {
    PopulationWindow = daysPerSeason;
    ProductionWindow = Math.Max(1, (int)Math.Round(daysPerSeason / 3f));
    foreach (VillageMetric metric in Enum.GetValues(typeof(VillageMetric)))
      values[metric] = new List<float>();
  }

  /// <summary>Values of a metric, one per day, first day first. The list grows as the game goes on.</summary>
  public IReadOnlyList<float> Get(VillageMetric metric) => values[metric];

  /// <summary>Must be called once per day, in order.</summary>
  public void Record(VillageDay day)
  {
    days.Add(day);
    VillageDay first = days[0];

    Add(VillageMetric.Villagers, day.Villagers);
    Add(VillageMetric.RecentBirths, GetChange(past => past.TotalBirths, PopulationWindow));
    Add(VillageMetric.RecentLosses, GetChange(past => past.TotalLosses, PopulationWindow));
    Add(VillageMetric.Energy, day.Energy01 * 100f);
    Add(VillageMetric.Health, day.Health01 * 100f);
    Add(VillageMetric.Homeless, day.Homeless01 * 100f);
    Add(VillageMetric.FoodPerDay, GetDailyAverage(past => past.TotalFoodProduced));
    Add(VillageMetric.WoodPerDay, GetDailyAverage(past => past.TotalWoodProduced));
    Add(VillageMetric.FoodStored, day.FoodStored);
    Add(VillageMetric.WoodStored, day.WoodStored);
    Add(VillageMetric.FoodOnLand, GetPercent(day.FoodOnLand, first.FoodOnLand));
    Add(VillageMetric.WoodOnLand, GetPercent(day.WoodOnLand, first.WoodOnLand));
  }

  private void Add(VillageMetric metric, float value) => values[metric].Add(value);

  private static float GetPercent(int amount, int reference) => reference > 0 ? 100f * amount / reference : 0f;

  // How much a total has grown over the last days, or since the start if the game is younger
  private int GetChange(Func<VillageDay, int> total, int window)
  {
    int last = days.Count - 1;
    return total(days[last]) - total(days[Math.Max(0, last - window)]);
  }

  private float GetDailyAverage(Func<VillageDay, int> total)
  {
    int elapsed = Math.Min(days.Count - 1, ProductionWindow);
    return elapsed > 0 ? (float)GetChange(total, ProductionWindow) / elapsed : 0f;
  }
}
