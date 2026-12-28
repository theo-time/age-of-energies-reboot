using UnityEngine;

/// <summary>
/// The fire of a house. HeatingSystem feeds it; villagers only read IsLit.
/// </summary>
public class Hearth
{
  public bool IsLit { get; private set; }

  // Wood owed to the fire. Fractions add up until a whole piece is burnt.
  private float woodOwed;

  /// <summary>
  /// Burns the wood due for one heating step. takeWood(amount) returns how much wood was really found.
  /// The fire goes out when a piece is due and nobody provides it.
  /// </summary>
  public void Burn(float wood, System.Func<int, int> takeWood)
  {
    woodOwed += wood;
    int due = Mathf.FloorToInt(woodOwed);
    if (due == 0)
      return;

    int found = takeWood(due);
    IsLit = found >= due;
    // A missed piece is not owed twice, so the fire starts again as soon as there is wood
    woodOwed = IsLit ? woodOwed - due : 0f;
  }

  public void Extinguish()
  {
    IsLit = false;
    woodOwed = 0f;
  }
}
