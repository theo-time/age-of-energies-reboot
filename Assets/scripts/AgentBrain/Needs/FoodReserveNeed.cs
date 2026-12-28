using UnityEngine;

/// <summary>
/// Need to have food put aside before winter. Villagers fill their own reserve in autumn and eat it when they are hungry.
/// </summary>
public class FoodReserveNeed : Need
{
  private readonly GameConfig config;

  public FoodReserveNeed(GameConfig gameConfig) : base(NeedPriority.FoodReserve)
  {
    config = gameConfig;
  }

  public override string Name => "FoodReserve";

  public override bool IsFulfilled(Agent agent)
  {
    GameCalendar calendar = TimeManager.Instance.Calendar;
    return calendar.Season != Season.Autumn
      || calendar.Day < agent.nextStockingDay
      || agent.resources.GetAmount(ResourceType.Berries) >= GetReserve(config);
  }

  /// <summary>Food one villager puts aside.</summary>
  public static int GetReserve(GameConfig config)
  {
    return Mathf.CeilToInt(config.village.foodReserveDays * config.calendar.ticksPerDay * config.agent.hungerIncreasePerTick);
  }
}
