/// <summary>
/// Gathers wood until the agent carries the target amount.
/// </summary>
public class ChopWoodTask : Task
{
  public override TaskName name => TaskName.ChopWood;

  private readonly int targetWoodAmount;

  public ChopWoodTask(Agent agent, int targetWoodAmount, TaskContext context = null, Need fulfilledNeed = null)
    : base(agent, context, fulfilledNeed)
  {
    this.targetWoodAmount = targetWoodAmount;
  }

  protected override void Perform()
  {
    // The law is checked again here: a tile can be closed while the villager is on the way
    if (CanChop(agent.currentTile))
    {
      GatherAction.Execute(agent, agent.currentTile, ResourceType.Wood, 1);
      agent.stopMoving(); // Also clears the target flag
    }
    else if (CanChop(agent.targetTile))
    {
      agent.moveTowardsTile(agent.targetTile);
    }
    else
    {
      agent.Brain.FindResource(ResourceType.Wood);
    }
  }

  private bool CanChop(Tile tile)
  {
    return (object)tile != null && tile.GetResourceAmount(ResourceType.Wood) > 0 && agent.MayUseTile(tile);
  }

  protected override bool CheckIfComplete()
  {
    return agent.resources.GetAmount(ResourceType.Wood) >= targetWoodAmount;
  }
}
