using UnityEngine;

public class HungerNeed : Need
{
  private readonly GameConfig config;

  public HungerNeed(GameConfig gameConfig)
  {
    config = gameConfig;
  }

  public override string Name => "Hunger";
  public override int Priority => 0;  // Highest priority

  public override bool IsFulfilled(Agent agent)
  {
    return agent.hunger < config.agent.hungerThreshold;
  }
}
