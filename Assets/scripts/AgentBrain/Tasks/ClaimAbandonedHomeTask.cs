using UnityEngine;

/// <summary>
/// Task to claim an abandoned home if one is available within range.
/// This task always completes (even if no home found), allowing the BuildHouseTask to continue.
/// </summary>
public class ClaimAbandonedHomeTask : Task
{
  public override TaskName name => TaskName.ClaimAbandonedHome;

  private const int DEFAULT_SEARCH_RANGE = 10;
  private bool hasAttempted = false;

  public ClaimAbandonedHomeTask(Agent agent, TaskContext context = null) : base(agent, context)
  {
  }

  protected override void Perform()
  {
    hasAttempted = true;

    // If agent already has a home, skip
    if (agent.HasHome())
    {
      agent.logger?.LogInfo("Already has a home, skipping abandoned home search");
      return;
    }

    // Search for abandoned home
    var gridEnvironment = GridEnvironment.Instance;
    if (gridEnvironment == null)
    {
      Debug.LogError("ClaimAbandonedHomeTask: GridEnvironment not found");
      return;
    }
    Building abandonedHome = gridEnvironment.FetchAbandonedHomeInRange(agent.currentTile, DEFAULT_SEARCH_RANGE);

    if (abandonedHome != null)
    {
      // Found an abandoned home, try to claim it
      bool success = SetHomeAction.Execute(agent, abandonedHome);

      if (success)
      {
        agent.logger?.LogInfo($"Claimed abandoned home at {abandonedHome.Tile.GridPosition}");
      }
      else
      {
        agent.logger?.LogWarning($"Failed to claim abandoned home at {abandonedHome.Tile.GridPosition}");
      }
    }
    else
    {
      ConstructionSite abandonedSite = gridEnvironment.FetchAbandonedHomeSiteInRange(agent.currentTile, DEFAULT_SEARCH_RANGE);
      if (abandonedSite != null)
      {
        abandonedSite.SetOwner(agent);
        agent.logger?.LogInfo($"Claimed unfinished home at {abandonedSite.Tile.GridPosition}");
      }
      else
      {
        agent.logger?.LogInfo("No abandoned homes found in range, will build new home");
      }
    }
  }

  protected override bool CheckIfComplete()
  {
    // Always complete after first attempt
    return hasAttempted;
  }
}
