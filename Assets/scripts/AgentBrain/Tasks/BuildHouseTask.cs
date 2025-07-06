
using System.Collections.Generic;
using UnityEngine;

public class BuildHouseTask : Task
{
  private Queue<Task> subTasks = new Queue<Task>();

  private BuildingData buildingData = Resources.Load<BuildingData>("Buildings/WoodenHouse");

  public BuildHouseTask(Agent agent) : base(agent)
  {
    Debug.Log(buildingData);
    context.Set("buildingData", buildingData);

    subTasks.Enqueue(new ChooseHomePositionTask(agent, context));
    subTasks.Enqueue(new MoveToHomePositionTask(agent, context));
    subTasks.Enqueue(new ChopWoodTask(agent, context));
    subTasks.Enqueue(new SetConstructionSiteTask(agent, context));
    subTasks.Enqueue(new ConstructBuildingTask(agent, context));
  }

  protected override void Perform()
  {
    if (subTasks.Count > 0)
    {
      Task current = subTasks.Peek();
      current.Execute();

      if (current.IsComplete())
      {
        Debug.Log($"[SUCCESS] Sub-task completed: {current.GetType().Name}");
        subTasks.Dequeue();
        Debug.Log($"Switching to next sub-task:  {subTasks.Peek().GetType().Name}");
      }
    }
  }

  protected override bool CheckIfComplete()
  {
    // Debug.Log($"[BuildHouseTask] Sub-tasks remaining: {subTasks.Count}");
    if (subTasks.Count == 0)
    {
      Debug.Log("[SUCCESS] Agent a construit sa maison.");
    }
    return subTasks.Count == 0;
  }
}
