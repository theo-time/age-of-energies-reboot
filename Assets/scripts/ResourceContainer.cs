
using System.Collections.Generic;
using System;

public class ResourceContainer
{
  private static readonly int resourceCount = Enum.GetValues(typeof(ResourceType)).Length;

  // By resource. Read all the time, so no dictionary
  private readonly int[] resources = new int[resourceCount];
  public event Action OnChanged;

  // Constructor to initialize with a dictionary of resources
  public ResourceContainer(Dictionary<ResourceType, int> initialResources = null)
  {
    // Apply initial values if provided
    if (initialResources != null)
    {
      foreach (var kvp in initialResources)
      {
        resources[(int)kvp.Key] = kvp.Value;
      }
    }
  }

  /// <summary>
  /// Get resource amount with ZERO checks - direct array access.
  /// </summary>
  public int GetAmount(ResourceType resource)
  {
    return resources[(int)resource];
  }

  public Dictionary<ResourceType, int> getResources()
  {
    var copy = new Dictionary<ResourceType, int>();
    for (int i = 0; i < resourceCount; i++)
      copy[(ResourceType)i] = resources[i];
    return copy;
  }

  public void Add(ResourceType resource, int amount)
  {
    resources[(int)resource] += amount;
    OnChanged?.Invoke();
  }

  public bool Remove(ResourceType resource, int amount)
  {
    int currentAmount = resources[(int)resource];
    if (currentAmount >= amount)
    {
      resources[(int)resource] = currentAmount - amount;
      OnChanged?.Invoke();
      return true;
    }
    return false;
  }

  public bool HasResources(Dictionary<ResourceType, int> requiredResources)
  {
    foreach (var kvp in requiredResources)
    {
      if (resources[(int)kvp.Key] < kvp.Value)
        return false;
    }
    return true;
  }

  public void Consume(Dictionary<ResourceType, int> requiredResources)
  {
    bool changed = false;
    foreach (var kvp in requiredResources)
    {
      resources[(int)kvp.Key] -= kvp.Value;
      changed = true;
    }
    if (changed)
    {
      OnChanged?.Invoke();
    }
  }
}
