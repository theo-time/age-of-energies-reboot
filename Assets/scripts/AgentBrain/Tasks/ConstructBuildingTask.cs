// using System.Diagnostics;
using UnityEngine;

public class ConstructBuildingTask : Task
{
  public override TaskName name => TaskName.ConstructBuilding;


  private bool isMoving = false;

  private float workAmountPerTick;

  private BuildingData targetBuildingData;

  private ConstructionSite constructionSite;

  public ConstructBuildingTask(Agent agent, TaskContext context = null) : base(agent, context)
  {
    this.workAmountPerTick = agent.GetBuildingSpeed();
  }

  protected override void Perform()
  {
    this.targetBuildingData = context.Get<BuildingData>("buildingData");
    this.constructionSite = agent.targetHomeTile.GetBuilding() as ConstructionSite;

    if (agent.targetHomeTile == null) return;

    // Vérifie si l'agent est déjà sur la bonne tile
    if (!agent.IsOnTile(agent.targetHomeTile))
    {
      agent.logger?.LogInfo($"IsMoving: {agent.IsMoving}. Direction: {agent.Direction}. Target tile: {agent.targetHomeTile.GridPosition}");
      agent.logger?.LogInfo($"Agent not on construction site tile. Moving towards {agent.targetHomeTile.GridPosition}");
      if (!isMoving)
      {
        agent.moveTowardsTile(agent.targetHomeTile);
        isMoving = true;
      }
      return;
    }
    agent.logger?.LogInfo($"Arrived at construction site on tile {agent.targetHomeTile.GridPosition} position {agent.gridPosition}");



    if (this.constructionSite == null)
    {
      agent.logger?.LogInfo("No construction Site, cannot work on building construction");
      Debug.LogError($"ConstructBuildingTask: No construction site found on target tile {agent.targetHomeTile.GridPosition} for agent {agent.name}");
      return;
    }

    // Si déjà sur place, travailler
    if (isMoving)
    {
      agent.logger?.LogInfo("Stop moving to start working on construction");
      agent.stopMoving();
      isMoving = false;
    }
    constructionSite.WorkOn(workAmountPerTick);
  }

  protected override bool CheckIfComplete()
  {
    if (agent.targetHomeTile == null || targetBuildingData == null || !agent.targetHomeTile.HasBuilding())
      return false;

    Building currentBuilding = agent.targetHomeTile.GetBuilding();
    if (currentBuilding is ConstructionSite)
      return false;

    bool isComplete = currentBuilding.GetBuildingData() == targetBuildingData;

    if (isComplete)
    {
      // Store the completed building in context for use by subsequent tasks
      context.Set("CompletedBuilding", currentBuilding);

      // CRITICAL: For residential buildings (HousingCapacity > 0), immediately claim to prevent race condition
      // For non-residential buildings (farms, workshops, etc.), skip auto-claiming
      if (currentBuilding.HousingCapacity > 0)
      {
        bool claimed = SetHomeAction.Execute(agent, currentBuilding);
        if (claimed)
        {
          agent.logger?.LogInfo($"Immediately claimed newly constructed home at {currentBuilding.Tile.GridPosition}");
        }
        else
        {
          Debug.LogWarning($"Failed to immediately claim constructed home for agent {agent.name}. Another agent may have stolen it!");
        }
      }
    }

    return isComplete;
  }
}
