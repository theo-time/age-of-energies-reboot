using UnityEngine;

/// <summary>
/// Burns heating wood in every lived-in house during the cold season.
/// The rate comes from ColdConfig.heatingWoodPerWinter.
/// </summary>
[DefaultExecutionOrder(100)]
public class HeatingSystem : MonoBehaviour
{
  [SerializeField] private GameConfig config;

  private GameCalendar calendar;
  private float woodPerStep;
  private bool hasFires;

  void Start()
  {
    calendar = TimeManager.Instance.Calendar;
    woodPerStep = (float)config.cold.heatingWoodPerWinter * config.cold.heatingTickInterval / calendar.TicksPerSeason;
    TimeManager.Instance.OnSimulationTick += OnSimulationTick;
  }

  void OnDestroy()
  {
    if (TimeManager.Instance != null)
      TimeManager.Instance.OnSimulationTick -= OnSimulationTick;
  }

  private void OnSimulationTick(long tick)
  {
    if (tick % config.cold.heatingTickInterval != 0)
      return;

    if (config.cold.IsCold(calendar.Season))
      BurnWood();
    else if (hasFires)
      ExtinguishAll();
  }

  private void BurnWood()
  {
    hasFires = true;
    foreach (Building building in GridEnvironment.Instance.Buildings)
    {
      if (building.Hearth == null)
        continue;

      if (building.Inhabitants.Count > 0)
        building.Hearth.Burn(woodPerStep, amount => TakeWood(building, amount));
      else
        building.Hearth.Extinguish();
    }
  }

  // Who pays for the fire depends on the ruler: the store first, the store in the last resort, or the household alone
  private int TakeWood(Building house, int amount)
  {
    Village village = house.Inhabitants[0].Village;
    DistributionRule rule = village.Policy.GetDistribution(ResourceType.Wood);

    int taken = rule.Allows(isNeedy: false) ? village.Store.Withdraw(ResourceType.Wood, amount) : 0;
    taken += house.TakeFromInhabitants(ResourceType.Wood, amount - taken);
    if (taken < amount && rule.Allows(isNeedy: true))
      taken += village.Store.Withdraw(ResourceType.Wood, amount - taken);
    return taken;
  }

  /// <summary>Whether the common store heats every house, and has enough wood for it.</summary>
  /// <param name="woodPerHouse">What each house still needs</param>
  public static bool IsHeatedByStore(Village village, float woodPerHouse)
  {
    if (!village.Policy.GetDistribution(ResourceType.Wood).Allows(isNeedy: false))
      return false;

    int houses = 0;
    foreach (Building building in GridEnvironment.Instance.Buildings)
    {
      if (building.Hearth != null && building.Inhabitants.Count > 0)
        houses++;
    }
    return village.Store.GetAmount(ResourceType.Wood) >= woodPerHouse * houses;
  }

  private void ExtinguishAll()
  {
    hasFires = false;
    foreach (Building building in GridEnvironment.Instance.Buildings)
      building.Hearth?.Extinguish();
  }

  /// <summary>
  /// Wood a house still has to burn until the end of the coming (or current) cold season.
  /// Zero in the seasons when it is too early to prepare.
  /// </summary>
  public static float GetWoodNeededUntilSpring(GameConfig config, GameCalendar calendar)
  {
    switch (calendar.Season)
    {
      case Season.Autumn:
        return config.cold.heatingWoodPerWinter;
      case Season.Winter:
        float daysLeft = calendar.DaysLeftInSeason - calendar.DayProgress01;
        return config.cold.heatingWoodPerWinter * daysLeft / calendar.DaysPerSeason;
      default:
        return 0f;
    }
  }
}
