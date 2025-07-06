public class ConstructBuildingTask : Task
{
  private ConstructionSite site;
  private bool isMoving = false;

  private float workAmountPerTick;

  private Tile targetTile;

  public ConstructBuildingTask(Agent agent, Tile targetTile) : base(agent)
  {
    this.targetTile = targetTile;
    this.workAmountPerTick = agent.GetBuildingSpeed();
  }

  protected override void Perform()
  {
    this.site = targetTile?.GetBuilding() as ConstructionSite;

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
    return site == null || site.Progress >= 1f;
  }
}
