using System.Collections.Generic;

public enum GameOutcome
{
  Playing,
  Won,
  Lost
}

/// <summary>
/// The story of one game, written by GameSession as it goes and read by the end screen.
/// </summary>
public class GameReport
{
  public GameOutcome Outcome { get; set; } = GameOutcome.Playing;

  /// <summary>Villagers at the start of the game, then at the end of every season.</summary>
  public readonly List<int> PopulationBySeason = new List<int>();

  public Season EndSeason { get; set; }
  public int EndYear { get; set; }
  public int Births { get; set; }
  public int Departures { get; set; }
  public Dictionary<string, int> DeathsByCause { get; set; } = new Dictionary<string, int>();

  /// <summary>Wood still standing, compared with the first day. 1 = as much as at the start.</summary>
  public float ForestLeft { get; set; }

  /// <summary>
  /// Rules of the end: lost as soon as nobody is left, won when the last year ends with somebody still there.
  /// </summary>
  public static GameOutcome Judge(int population, int yearsCompleted, int yearsToSurvive)
  {
    if (population == 0)
      return GameOutcome.Lost;
    return yearsCompleted >= yearsToSurvive ? GameOutcome.Won : GameOutcome.Playing;
  }
}
