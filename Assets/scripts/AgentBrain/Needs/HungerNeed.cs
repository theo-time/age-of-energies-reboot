using UnityEngine;

public class HungerNeed : Need
{
  public override string Name => "Hunger";

  public override bool IsFulfilled(Agent agent)
  {
    return agent.hunger < 70f;
  }
}
