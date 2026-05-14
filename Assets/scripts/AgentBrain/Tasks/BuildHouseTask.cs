
using System.Collections.Generic;
using UnityEngine;

public class BuildHouseTask : Task
{
  public override TaskName name => TaskName.BuildHouse;

  private Queue<Task> subTasks = new Queue<Task>();
  private Task currentSubTask;

  private BuildingData buildingData = Resources.Load<BuildingData>("Buildings/FarmHouse");

  public BuildHouseTask(Agent agent) : base(agent)
  {
    context.Set("buildingData", buildingData);

    // Try to claim an abandoned home first
    subTasks.Enqueue(new ClaimAbandonedHomeTask(agent, context));

    // If no abandoned home found, build a new one
    subTasks.Enqueue(new ChooseHomePositionTask(agent, context));
    subTasks.Enqueue(new MoveToHomePositionTask(agent, context));
    subTasks.Enqueue(new ChopWoodTask(agent, context));
    subTasks.Enqueue(new SetConstructionSiteTask(agent, context));
    subTasks.Enqueue(new ConstructBuildingTask(agent, context));
    subTasks.Enqueue(new SetHomeTask(agent, context));
  }

  protected override void Perform()
  {
    if (subTasks.Count > 0)
    {
      Task current = subTasks.Peek();

      // Log when starting a new subtask
      if (currentSubTask != current)
      {
        currentSubTask = current;
        agent.logger?.LogInfo($"starting subtask [{current.name}].");
      }

      bool subtaskComplete = current.Execute();

      if (subtaskComplete)
      {
        subTasks.Dequeue();

        // If agent now has a home (claimed abandoned or built new), skip remaining subtasks
        if (agent.HasHome())
        {
          subTasks.Clear();
          agent.logger?.LogInfo("Home acquired, completing BuildHouseTask");
        }
      }
    }
  }

  protected override bool CheckIfComplete()
  {
    return subTasks.Count == 0;
  }
}
