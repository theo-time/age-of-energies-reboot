public class ConstructBuildingTask : Task
{
  private ConstructionSite site;
  private bool isMoving = false;

  private float workAmountPerTick;

  private BuildingData targetBuildingData;

  public ConstructBuildingTask(Agent agent, TaskContext context = null) : base(agent, context)
  {
    this.workAmountPerTick = agent.GetBuildingSpeed();
  }

  protected override void Perform()
  {
    this.site = context.Get<Tile>("TargetTile").GetBuilding() as ConstructionSite;
    this.targetBuildingData = context.Get<BuildingData>("buildingData");

    if (site == null || site.Tile == null) return;

    // Vérifie si l'agent est déjà sur la bonne tile
    if (!agent.IsOnTile(site.Tile))
    {
      if (!isMoving)
      {
        agent.moveTowardsTile(site.Tile);
        isMoving = true;
      }
      return;
    }

    // Si déjà sur place, travailler
    site.WorkOn(workAmountPerTick);
  }

  protected override bool CheckIfComplete()
  {
    return site && site.name == targetBuildingData.name;
  }
}
