using System;
using System.Collections.Generic;

/// <summary>
/// What the village owns in common. Each resource has a capacity, which buildings can raise.
/// </summary>
public class CommonStore
{
  public const int Unlimited = int.MaxValue;

  private readonly ResourceContainer content = new ResourceContainer();
  private readonly Dictionary<ResourceType, int> capacities = new Dictionary<ResourceType, int>();

  public int GetAmount(ResourceType resourceType) => content.GetAmount(resourceType);

  // A resource without a declared capacity is unlimited
  public int GetCapacity(ResourceType resourceType)
  {
    return capacities.TryGetValue(resourceType, out int capacity) ? capacity : Unlimited;
  }

  public int GetFreeSpace(ResourceType resourceType)
  {
    return Math.Max(0, GetCapacity(resourceType) - GetAmount(resourceType));
  }

  public void SetCapacity(ResourceType resourceType, int capacity)
  {
    capacities[resourceType] = capacity;
  }

  public void AddCapacity(ResourceType resourceType, int extra)
  {
    if (GetCapacity(resourceType) != Unlimited)
      capacities[resourceType] += extra;
  }

  /// <summary>Stores as much as fits. Returns the amount accepted.</summary>
  public int Deposit(ResourceType resourceType, int amount)
  {
    int accepted = Math.Min(amount, GetFreeSpace(resourceType));
    if (accepted > 0)
      content.Add(resourceType, accepted);
    return accepted;
  }

  /// <summary>Takes up to the given amount. Returns the amount really taken.</summary>
  public int Withdraw(ResourceType resourceType, int amount)
  {
    int taken = Math.Min(amount, GetAmount(resourceType));
    if (taken > 0)
      content.Remove(resourceType, taken);
    return taken;
  }

  public bool HasResources(Dictionary<ResourceType, int> cost) => content.HasResources(cost);

  /// <summary>Pays the whole cost, or nothing if something is missing.</summary>
  public bool TryPay(Dictionary<ResourceType, int> cost)
  {
    if (!content.HasResources(cost))
      return false;
    content.Consume(cost);
    return true;
  }
}
