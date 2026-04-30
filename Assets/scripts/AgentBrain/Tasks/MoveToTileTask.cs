using UnityEngine;

/// <summary>
/// Generic task to move an agent to a target tile specified in context.
/// Reusable across different task workflows.
/// </summary>
public class MoveToTileTask : Task
{
  public override string Name => "MoveToTile";

  private readonly string contextKey;
  private Tile targetTile;
  private bool isMoving = false;

  public MoveToTileTask(Agent agent, TaskContext context = null, string tileContextKey = "TargetTile")
      : base(agent, context)
  {
    this.contextKey = tileContextKey;
  }

  protected override void Perform()
  {
    // Get target tile from context
    if (targetTile == null && context.Has(contextKey))
    {
      targetTile = context.Get<Tile>(contextKey);
    }

    if (targetTile == null)
    {
      AgentDebug.LogWarning($"<{agent.name}>: MoveToTileTask has no target tile in context key '{contextKey}'");
      return;
    }

    // Check if already at destination
    if (agent.IsOnTile(targetTile))
    {
      if (isMoving)
      {
        agent.stopMoving();
        isMoving = false;
      }
      return;
    }

    // Move toward target
    if (!isMoving)
    {
      agent.moveTowardsTile(targetTile);
      isMoving = true;
    }
  }

  protected override bool CheckIfComplete()
  {
    if (targetTile == null && context.Has(contextKey))
    {
      targetTile = context.Get<Tile>(contextKey);
    }

    return targetTile != null && agent.IsOnTile(targetTile);
  }
}
