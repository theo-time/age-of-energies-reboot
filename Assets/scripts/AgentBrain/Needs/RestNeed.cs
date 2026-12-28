using UnityEngine;

/// <summary>
/// Need for rest/sleep. Agent needs to rest when energy falls below threshold.
/// Priority 3 (after Hunger and Shelter).
/// </summary>
public class RestNeed : Need
{
  private readonly GameConfig config;

  public RestNeed(GameConfig gameConfig) : base(1)  // Second priority
  {
    config = gameConfig;
  }

  public override string Name => "Rest";

  public override bool IsFulfilled(Agent agent)
  {
    return agent.energy >= config.agent.energyThreshold;
  }
}
