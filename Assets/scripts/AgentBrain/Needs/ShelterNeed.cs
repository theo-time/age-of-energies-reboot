public class ShelterNeed : Need
{
  public override string Name => "Shelter";

  public ShelterNeed() : base(2) { }  // Third priority

  // Satisfied once the agent's chosen home tile has a completed (non-site) building
  public override bool IsFulfilled(Agent agent)
  {
    return agent.homeBuilding != null;
  }
}
