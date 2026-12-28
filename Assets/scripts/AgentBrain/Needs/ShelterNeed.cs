public class ShelterNeed : Need
{
  public override string Name => "Shelter";

  public ShelterNeed() : base(3) { }  // After Hunger, Rest and Warmth

  // Satisfied once the agent's chosen home tile has a completed (non-site) building
  public override bool IsFulfilled(Agent agent)
  {
    return agent.homeBuilding != null;
  }
}
