using UnityEngine;

public class HungerNeed : Need
{
  private readonly GameConfig config;

  public HungerNeed(GameConfig gameConfig) : base(0)  // Highest priority
  {
    config = gameConfig;
  }

  public override string Name => "Hunger";

  public override bool IsFulfilled(Agent agent)
  {
    return agent.hunger < config.agent.hungerThreshold;
  }
}
