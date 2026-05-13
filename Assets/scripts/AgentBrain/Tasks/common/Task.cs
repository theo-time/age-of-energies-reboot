public abstract class Task
{
  protected Agent agent;
  private bool isComplete = false;
  private bool completionLogged = false;
  private bool hasStarted = false;
  private long taskStartTick = 0;
  protected TaskContext context;

  public abstract TaskName name { get; }

  public Task(Agent agent, TaskContext context = null)
  {
    this.agent = agent;
    this.context = context ?? new TaskContext();
  }

  // NE PAS overrider : appelle Perform si la tâche n'est pas finie
  // Returns true if task is complete, false if still running
  public bool Execute()
  {
    if (!isComplete)
    {
      // Record start time on first execution
      if (!hasStarted)
      {
        hasStarted = true;
        if (TimeManager.Instance != null)
        {
          taskStartTick = TimeManager.Instance.totalTicks;
        }
      }

      isComplete = CheckIfComplete();
      if (!isComplete)
      {
        Perform();
        isComplete = CheckIfComplete(); // Re-vérifie après action
      }

      // Log completion once with duration
      if (isComplete && !completionLogged)
      {
        string durationInfo = "";
        if (TimeManager.Instance != null && taskStartTick > 0)
        {
          long duration = TimeManager.Instance.totalTicks - taskStartTick;
          durationInfo = $" (duration: {duration} ticks)";
        }
        agent.logger?.LogInfo($"task [{name}] is complete{durationInfo}.");
        completionLogged = true;
      }
    }

    return isComplete;
  }

  // À surcharger dans les sous-classes
  protected abstract void Perform();
  protected abstract bool CheckIfComplete();
}
