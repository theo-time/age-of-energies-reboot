
using System.Collections.Generic;
using UnityEngine;

public class ChopWoodTask : Task
{

  public ChopWoodTask(Agent agent, TaskContext context = null) : base(agent, context)
  {
    // Optionally, you can initialize or log something here
    // Debug.Log("[INFO] ChopWoodTask initialized.");
  }

  protected override void Perform()
  {
    if (agent.currentTile.Resources.GetAmount("Wood") > 0)
    {
      Debug.Log("Agent is chopping wood...");
      agent.resources.Add("Wood", 1); // Simulate chopping wood
      agent.currentTile.Resources.Remove("Wood", 1); // Remove wood from the tile
      agent.stopMoving(); // Stop moving after chopping wood
    }
    else
    {
      if (agent.targetTile?.Resources.GetAmount("Wood") > 0)
        agent.moveTowardsTile(agent.targetTile);
      else
      {
        // Debug.LogWarning("[WARNING] No wood available to chop.");
        // Optionally, you could add logic to find another tile with wood
        agent.findResource("Wood");
        agent.stopMoving(); // Stop moving after chopping wood
      }
    }
  }

  protected override bool CheckIfComplete()
  {
    if (agent.resources.GetAmount("Wood") >= 20)
    {
      Debug.Log("[SUCCESS] Agent has chopped enough wood.");
    }
    return agent.resources.GetAmount("Wood") >= 20; // Check if the agent has enough wood
  }
}
