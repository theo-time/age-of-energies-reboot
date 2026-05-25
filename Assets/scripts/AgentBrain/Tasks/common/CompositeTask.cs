using System.Collections.Generic;

/// <summary>
/// Base class for composite tasks that manage a queue of subtasks.
/// Subclasses should populate subTasks in their constructor and override CheckIfComplete
/// to define when the composite goal is achieved (not just when subtasks are empty).
/// </summary>
public abstract class CompositeTask : Task
{
  protected Queue<Task> subTasks = new Queue<Task>();
  private Task currentSubTask;


  protected CompositeTask(Agent agent, TaskContext context = null, Need fulfilledNeed = null) : base(agent, context, fulfilledNeed)
  {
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
        // Always stop moving when a subtask completes, to prevent unintended movement if the next subtask doesn't involve movement
        if (agent.IsMoving)
          agent.stopMoving();
        // agent.logger?.LogInfo($"subtask [{current.name}] completed.");
        subTasks.Dequeue();
        if (subTasks.Count > 0)
          agent.logger?.LogInfo($"Starting subtask [{subTasks.Peek()?.name}] to achieve [{name}] goal.");

        // Allow early exit if goal is achieved
        if (CheckIfComplete())
        {
          subTasks.Clear();
          agent.logger?.LogInfo($"{name} goal achieved, clearing remaining subtasks.");
        }
      }
    }
  }

  public Task GetCurrentSubTask()
  {
    return subTasks.Count > 0 ? subTasks.Peek() : null;
  }
}
