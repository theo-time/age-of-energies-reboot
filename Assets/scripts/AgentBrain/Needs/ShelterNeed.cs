public class ShelterNeed : Need
{
  public override string Name => "Shelter";

  // Satisfied once the agent's chosen home tile has a completed (non-site) building
  public override bool IsFulfilled(Agent agent)
  {
    return agent.targetHomeTile != null
        && agent.targetHomeTile.HasBuilding()
        && !(agent.targetHomeTile.GetBuilding() is ConstructionSite);
  }
}
