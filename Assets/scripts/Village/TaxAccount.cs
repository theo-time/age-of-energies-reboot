using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Turns a tax rate into whole units for one villager. Fractions are kept for the next harvest, so that
/// wood gathered one piece at a time is taxed at the same rate as berries gathered by the dozen.
/// </summary>
public class TaxAccount
{
  private readonly Dictionary<ResourceType, float> fractionsDue = new Dictionary<ResourceType, float>();

  public int GetTaxDue(ResourceType resourceType, int gathered, float taxRate)
  {
    fractionsDue.TryGetValue(resourceType, out float due);
    due += gathered * taxRate;
    // The small tolerance hides float rounding: 5 x 0.2 must give 1
    int wholeUnits = Mathf.Min(gathered, Mathf.FloorToInt(due + 0.0001f));
    fractionsDue[resourceType] = due - wholeUnits;
    return wholeUnits;
  }
}
