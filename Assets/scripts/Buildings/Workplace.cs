/// <summary>
/// A public building that needs regular workers. Villagers with time left take a free place, and keep it until
/// they die or leave. Subclasses say when there is work and what a moment of work does.
/// </summary>
public abstract class Workplace : Building
{
  private Agent[] workers = new Agent[0];

  public int Places => workers.Length;
  public int WorkerCount { get; private set; }
  public bool HasFreePlace => WorkerCount < Places;

  /// <summary>Called once by the village when the building is finished.</summary>
  public abstract void Open(CommonStore store, Production production);

  /// <summary>Whether somebody holding this place has something to do now.</summary>
  protected abstract bool HasWork(int place);

  /// <summary>Some work, during the given number of simulation ticks.</summary>
  protected abstract void Work(int place, int ticks);

  /// <summary>Where the worker stands today.</summary>
  protected virtual Tile GetWorkTile(int place) => Tile;

  public bool HasWorkFor(Agent worker) => HasWork(GetPlace(worker));
  public void Work(Agent worker) => Work(GetPlace(worker), worker.Brain.ElapsedTicks);
  public Tile GetWorkTile(Agent worker) => GetWorkTile(GetPlace(worker));

  /// <summary>Whether a newcomer would have something to do right now.</summary>
  public bool IsHiring() => HasFreePlace && HasWork(GetPlace(null));

  protected void SetPlaces(int count)
  {
    workers = new Agent[count];
  }

  public void AddWorker(Agent agent)
  {
    workers[GetPlace(null)] = agent;
    agent.workplace = this;
    WorkerCount++;
  }

  public void RemoveWorker(Agent agent)
  {
    workers[GetPlace(agent)] = null;
    agent.workplace = null;
    WorkerCount--;
  }

  // The place of a worker, or the first free one for null
  private int GetPlace(Agent agent) => System.Array.FindIndex(workers, worker => (object)worker == (object)agent);
}
