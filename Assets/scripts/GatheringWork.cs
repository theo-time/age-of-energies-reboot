/// <summary>
/// Work on one tile that gives whole units now and then. Keeps the part of a unit already done between two moments of work.
/// </summary>
public class GatheringWork
{
  private object place;
  private ResourceType resourceType;
  private float done;

  /// <summary>Whether the last work was on this resource and in this place.</summary>
  public bool IsOn(object place, ResourceType resourceType) => ReferenceEquals(this.place, place) && this.resourceType == resourceType;

  /// <summary>Adds some work. Going somewhere else loses the unit that was started.</summary>
  /// <returns>Whole units finished now</returns>
  public int Work(object place, ResourceType resourceType, float amount)
  {
    if (!IsOn(place, resourceType))
    {
      this.place = place;
      this.resourceType = resourceType;
      done = 0f;
    }

    done += amount;
    int units = (int)(done + 0.0001f); // Many small steps must still add up to a whole one
    done -= units;
    return units;
  }

  public void Stop() => place = null;
}
