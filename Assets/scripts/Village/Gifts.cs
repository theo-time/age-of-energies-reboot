using System;
using System.Collections.Generic;

/// <summary>Somebody a ruler can give something to.</summary>
public interface IGiftReceiver
{
  void ReceiveGift(ResourceType resourceType, int amount, float loyalty);
}

/// <summary>
/// One-off gifts from the common store: the same amount for every villager, who also becomes more loyal.
/// Each resource can only be given once in a while, or loyalty would simply be for sale.
/// </summary>
public class Gifts
{
  private readonly CommonStore store;
  private readonly GameConfig.GiftConfig config;
  private readonly Func<IReadOnlyList<IGiftReceiver>> getVillagers;
  private readonly Func<int> getDay;
  private readonly Dictionary<ResourceType, int> lastGiftDay = new Dictionary<ResourceType, int>();

  public event Action<ResourceType> Given;

  public Gifts(CommonStore store, GameConfig.GiftConfig config, Func<IReadOnlyList<IGiftReceiver>> getVillagers, Func<int> getDay)
  {
    this.store = store;
    this.config = config;
    this.getVillagers = getVillagers;
    this.getDay = getDay;
  }

  public int GetCost(ResourceType resourceType) => GetShare(resourceType) * getVillagers().Count;

  /// <summary>Days before this resource can be given again, 0 when it can be given now.</summary>
  public int GetDaysToWait(ResourceType resourceType)
  {
    return lastGiftDay.TryGetValue(resourceType, out int day) ? Math.Max(0, day + config.daysBetween - getDay()) : 0;
  }

  public bool CanGive(ResourceType resourceType)
  {
    int cost = GetCost(resourceType);
    return cost > 0 && GetDaysToWait(resourceType) == 0 && store.GetAmount(resourceType) >= cost;
  }

  public bool Give(ResourceType resourceType)
  {
    if (!CanGive(resourceType))
      return false;

    store.Withdraw(resourceType, GetCost(resourceType));
    lastGiftDay[resourceType] = getDay();
    foreach (IGiftReceiver villager in getVillagers())
      villager.ReceiveGift(resourceType, GetShare(resourceType), config.loyaltyGain);
    Given?.Invoke(resourceType);
    return true;
  }

  private int GetShare(ResourceType resourceType) => resourceType == ResourceType.Wood ? config.woodPerVillager : config.foodPerVillager;
}
