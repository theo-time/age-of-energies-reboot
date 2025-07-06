public abstract class Task
{
  protected Agent agent;
  private bool isComplete = false;

  public Task(Agent agent)
  {
    this.agent = agent;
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
