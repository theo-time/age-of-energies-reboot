using System;

/// <summary>
/// What grows on a field over a year. Each worker tends an equal share; the harvest is the sum of the shares.
/// Plain class: CropField connects it to the calendar, the workers and the store.
/// </summary>
public class Crop
{
  private readonly int fullHarvest;
  private readonly float[] tended; // Per share, 0 to 1

  private int harvest;
  private int delivered;

  /// <summary>Food still standing in the field.</summary>
  public int Remaining => harvest - delivered;

  public Crop(int fullHarvest, int shares)
  {
    this.fullHarvest = fullHarvest;
    tended = new float[shares];
  }

  /// <summary>How well the field was tended so far, 0 to 1.</summary>
  public float Growth
  {
    get
    {
      float total = 0f;
      foreach (float share in tended)
        total += share;
      return total / tended.Length;
    }
  }

  public bool NeedsWork(int share) => tended[share] < 1f;

  public void Tend(int share, float work)
  {
    tended[share] = Math.Min(1f, tended[share] + work);
  }

  /// <summary>Ends the growing season: what was tended becomes the harvest.</summary>
  public void Ripen()
  {
    harvest = (int)Math.Round(fullHarvest * Growth);
    delivered = 0;
  }

  /// <summary>
  /// Brings in the part of the harvest that is due by now (0 to 1). store(amount) returns what was accepted:
  /// what does not fit stays in the field and is offered again next time.
  /// </summary>
  public void BringIn(float dueShare, Func<int, int> store)
  {
    int due = (int)Math.Round(harvest * dueShare) - delivered;
    if (due > 0)
      delivered += store(due);
  }

  /// <summary>Clears the field for next year. Whatever was still standing is lost.</summary>
  public void Clear()
  {
    harvest = 0;
    delivered = 0;
    Array.Clear(tended, 0, tended.Length);
  }
}
