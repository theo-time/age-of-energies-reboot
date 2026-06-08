
using System.Collections.Generic;
using System;

public class ResourceContainer
{
  // Pre-populate all resources with 0 for zero-check direct access
  private Dictionary<ResourceType, int> resources = new Dictionary<ResourceType, int>();
  public event Action OnChanged;

  // Constructor to initialize with a dictionary of resources
  public ResourceContainer(Dictionary<ResourceType, int> initialResources = null)
  {
    // Pre-populate ALL resource types with 0 to avoid any checks later
    foreach (ResourceType resourceType in Enum.GetValues(typeof(ResourceType)))
    {
      resources[resourceType] = 0;
    }

    // Apply initial values if provided
    if (initialResources != null)
    {
      foreach (var kvp in initialResources)
      {
        resources[kvp.Key] = kvp.Value;
      }
    }
  }

  /// <summary>
  /// Get resource amount with ZERO checks - direct dictionary access.
  /// Guaranteed safe because all ResourceType enum values are pre-populated.
  /// </summary>
  public int GetAmount(ResourceType resource)
  {
    return resources[resource];
  }

  public Dictionary<ResourceType, int> getResources()
  {
    return new Dictionary<ResourceType, int>(resources);
  }

  public void Add(ResourceType resource, int amount)
  {
    resources[resource] += amount;
    OnChanged?.Invoke();
  }

  public bool Remove(ResourceType resource, int amount)
  {
    int currentAmount = resources[resource];
    if (currentAmount >= amount)
    {
      resources[resource] = currentAmount - amount;
      OnChanged?.Invoke();
      return true;
    }
    return false;
  }

  public bool HasResources(Dictionary<ResourceType, int> requiredResources)
  {
    foreach (var kvp in requiredResources)
    {
      if (resources[kvp.Key] < kvp.Value)
        return false;
    }
    return true;
  }

  public void Consume(Dictionary<ResourceType, int> requiredResources)
  {
    bool changed = false;
    foreach (var kvp in requiredResources)
    {
      resources[kvp.Key] -= kvp.Value;
      changed = true;
    }
    if (changed)
    {
      OnChanged?.Invoke();
    }
  }

  public Dictionary<ResourceType, int> GetAll() => new Dictionary<ResourceType, int>(resources);
}
