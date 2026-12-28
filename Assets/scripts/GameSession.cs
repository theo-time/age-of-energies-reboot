using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// The game around the simulation: watches how it goes, decides when it is won or lost, and restarts it.
/// The simulation does not know about it. With SessionConfig.endless it only watches (sandbox).
/// </summary>
[DefaultExecutionOrder(110)] // After Population, which creates the first villagers
public class GameSession : MonoBehaviour
{
  public static GameSession Instance { get; private set; }

  [SerializeField] private GameConfig config;

  public GameReport Report { get; } = new GameReport();

  /// <summary>Raised when the game is won or lost. The simulation is paused by then. A game continued after a win can still be lost.</summary>
  public event Action<GameReport> Ended;

  private GameCalendar calendar;
  private long startingWood;
  private bool hasContinued;

  void Awake()
  {
    if (Instance != null && Instance != this)
    {
      Destroy(gameObject);
      return;
    }
    Instance = this;
  }

  void Start()
  {
    calendar = TimeManager.Instance.Calendar;
    startingWood = CountStandingWood();
    Report.PopulationBySeason.Add(Population.Instance.populationSize);

    calendar.SeasonStarted += OnSeasonStarted;
    TimeManager.Instance.OnSimulationTick += OnSimulationTick;
  }

  void OnDestroy()
  {
    if (calendar != null)
      calendar.SeasonStarted -= OnSeasonStarted;
    if (TimeManager.Instance != null)
      TimeManager.Instance.OnSimulationTick -= OnSimulationTick;
  }

  private void OnSeasonStarted(Season season)
  {
    if (Report.Outcome == GameOutcome.Playing)
      Report.PopulationBySeason.Add(Population.Instance.populationSize);
  }

  private void OnSimulationTick(long tick)
  {
    if (config.session.endless || Report.Outcome != GameOutcome.Playing)
      return;

    // Once won, there is nothing more to win
    int yearsToSurvive = hasContinued ? int.MaxValue : config.session.yearsToSurvive;
    GameOutcome outcome = GameReport.Judge(Population.Instance.populationSize, calendar.Year - 1, yearsToSurvive);
    if (outcome != GameOutcome.Playing)
      End(outcome);
  }

  private void End(GameOutcome outcome)
  {
    Population population = Population.Instance;
    Report.Outcome = outcome;
    // A win is noticed on the first tick of the next year, but the story ends with the last one
    Report.EndYear = outcome == GameOutcome.Won ? config.session.yearsToSurvive : calendar.Year;
    Report.EndSeason = outcome == GameOutcome.Won ? Season.Winter : calendar.Season;
    Report.Births = population.births;
    Report.Departures = population.departedAgents;
    Report.DeathsByCause = new Dictionary<string, int>(population.causesOfDeathCount);
    Report.ForestLeft = startingWood > 0 ? (float)CountStandingWood() / startingWood : 0f;
    if (outcome == GameOutcome.Lost)
      Report.PopulationBySeason.Add(0);

    TimeManager.Instance.IsPaused = true;
    Ended?.Invoke(Report);
  }

  /// <summary>Goes on with the same village after a win, until nobody is left.</summary>
  public void Continue()
  {
    if (Report.Outcome != GameOutcome.Won)
      return;
    hasContinued = true;
    Report.Outcome = GameOutcome.Playing;
    TimeManager.Instance.IsPaused = false;
  }

  /// <summary>Starts a new game on a new map.</summary>
  public void Restart()
  {
    SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
  }

  private static long CountStandingWood()
  {
    return GridEnvironment.Instance.GetAllTiles().Sum(tile => (long)tile.GetResourceAmount(ResourceType.Wood));
  }
}
