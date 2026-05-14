
using System.Collections.Generic;
using UnityEngine;

public class ChopWoodTask : Task
{
  public override TaskName name => TaskName.ChopWood;

  private int targetWoodAmount = Resources.Load<BuildingData>("Buildings/FarmHouse").GetCostDictionary()[ResourceType.Wood];

  public ChopWoodTask(Agent agent, TaskContext context = null) : base(agent, context)
  {
    // Optionally, you can initialize or log something here
    // Debug.Log("[INFO] ChopWoodTask initialized.");
  }

  protected override void Perform()
  {
    if (agent.currentTile != null && agent.currentTile.GetResourceAmount(ResourceType.Wood) > 0)
    {
      agent.resources.Add(ResourceType.Wood, 1); // Simulate chopping wood
      agent.currentTile.RemoveResource(ResourceType.Wood, 1); // Remove wood from the tile
      agent.stopMoving(); // Stop moving after chopping wood

      // Clear target flag when we finish collecting from this tile
      if (agent.currentTile.GetResourceAmount(ResourceType.Wood) == 0 && agent.targetTile == agent.currentTile)
      {
        agent.targetTile.ClearTarget();
        agent.targetTile = null;
      }
    }
    else
    {
      if (agent.targetTile?.GetResourceAmount(ResourceType.Wood) > 0)
        agent.moveTowardsTile(agent.targetTile);
      else
      {
        // Debug.LogWarning("[WARNING] No wood available to chop.");
        // Optionally, you could add logic to find another tile with wood
        agent.Brain.FindResource(ResourceType.Wood);
      }
    }
  }

  protected override bool CheckIfComplete()
  {
    return agent.resources.GetAmount(ResourceType.Wood) >= targetWoodAmount; // Check if the agent has enough wood
  }
}
