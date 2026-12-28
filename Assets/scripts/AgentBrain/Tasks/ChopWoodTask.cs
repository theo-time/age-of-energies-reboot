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
    if (agent.currentTile != null && agent.currentTile.GetResourceAmount(ResourceType.Wood) > 0)
    {
      agent.resources.Add(ResourceType.Wood, 1); // Simulate chopping wood
      agent.currentTile.RemoveResource(ResourceType.Wood, 1); // Remove wood from the tile
      agent.stopMoving(); // Also clears the target flag
    }
    else if ((object)agent.targetTile != null && agent.targetTile.GetResourceAmount(ResourceType.Wood) > 0)
    {
      agent.moveTowardsTile(agent.targetTile);
    }
    else
    {
      agent.Brain.FindResource(ResourceType.Wood);
    }
  }

  protected override bool CheckIfComplete()
  {
    return agent.resources.GetAmount(ResourceType.Wood) >= targetWoodAmount;
  }
}
