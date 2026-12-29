using UnityEngine;

/// <summary>
/// Need for rest/sleep, from the moment energy falls below the threshold until it is full again:
/// somebody woken up by hunger goes back to sleep after the meal.
/// </summary>
public class RestNeed : Need
{
  public RestNeed() : base(NeedPriority.Rest)
  {
  }

  public override string Name => "Rest";

  public override bool IsFulfilled(Agent agent)
  {
    return !agent.IsTired;
  }
}
