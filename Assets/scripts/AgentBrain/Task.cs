public abstract class Task
{
  protected Agent agent;
  private bool isComplete = false;
  private bool completionLogged = false;
  protected TaskContext context;

  public abstract string Name { get; }

  public Task(Agent agent, TaskContext context = null)
  {
    this.agent = agent;
    this.context = context ?? new TaskContext();
  }

  // NE PAS overrider : appelle Perform si la tâche n'est pas finie
  public void Execute()
  {
    if (!isComplete)
    {
      isComplete = CheckIfComplete();
      if (!isComplete)
      {
        Perform();
        isComplete = CheckIfComplete(); // Re-vérifie après action
      }

      // Log completion once
      if (isComplete && !completionLogged)
      {
        AgentDebug.Log($"<{agent.name}>: task [{Name}] is complete.");
        completionLogged = true;
      }
    }
  }

  public bool IsComplete()
  {
    return isComplete;
  }

  // À surcharger dans les sous-classes
  protected abstract void Perform();
  protected abstract bool CheckIfComplete();
}
