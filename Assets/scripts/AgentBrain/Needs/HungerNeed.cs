using UnityEngine;

public class HungerNeed : Need
{
  private readonly GameConfig config;

  public HungerNeed(GameConfig gameConfig)
  {
    config = gameConfig;
  }

  public override string Name => "Hunger";
  public int _priority = 0;

  public override bool IsFulfilled(Agent agent)
  {
    return agent.hunger < config.agent.hungerThreshold;
  }
}
