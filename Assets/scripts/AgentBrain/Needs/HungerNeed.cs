using UnityEngine;

public class HungerNeed : Need
{
  public HungerNeed() : base(NeedPriority.Hunger) { }

  public override string Name => "Hunger";

  public override bool IsFulfilled(Agent agent)
  {
    return agent.hunger < agent.HungerThreshold;
  }
}
