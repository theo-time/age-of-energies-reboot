using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

/// <summary>
/// Tells how the game ended, and why, and offers a new one, or to go on after a win. Hidden until GameSession ends the game.
/// </summary>
[RequireComponent(typeof(UIDocument))]
public class EndScreen : MonoBehaviour
{
  private VisualElement screen;

  void Start()
  {
    screen = GetComponent<UIDocument>().rootVisualElement.Q("end-screen");
    screen.Q<Button>("restart").clicked += GameSession.Instance.Restart;
    screen.Q<Button>("continue").clicked += Continue;
    GameSession.Instance.Ended += Show;
    PointerOverUI.Register(IsShown);
  }

  void OnDestroy()
  {
    PointerOverUI.Unregister(IsShown);
    if (GameSession.Instance != null)
      GameSession.Instance.Ended -= Show;
  }

  // Covers everything while it is there
  private bool IsShown() => !screen.ClassListContains("hidden");

  private void Continue()
  {
    screen.AddToClassList("hidden");
    GameSession.Instance.Continue();
  }

  private void Show(GameReport report)
  {
    MapToolController.Instance.Select(null);

    bool won = report.Outcome == GameOutcome.Won;
    int lastPopulation = report.PopulationBySeason[report.PopulationBySeason.Count - 1];
    screen.Q<Label>("outcome").text = won ? $"The village lived through {report.EndYear} years" : "The village is gone";
    screen.Q<Label>("summary").text = won
      ? $"{lastPopulation} {(lastPopulation == 1 ? "villager lives" : "villagers live")} there today."
      : $"The last villager was lost in {report.EndSeason.ToString().ToLower()} of year {report.EndYear}.";

    // Nothing to continue with when nobody is left
    screen.Q("continue").EnableInClassList("hidden", !won);
    screen.Q("restart").EnableInClassList("button--on", !won);

    VisualElement chart = screen.Q("chart");
    chart.Clear();
    var lines = new LineChart(GameCalendar.SeasonsPerYear, DescribeSeason);
    lines.Show("Villagers at the end of each season", new[] { new LineChart.Series {
      Name = "Villagers", Color = LineChart.Amber, Values = report.PopulationBySeason.Select(count => (float)count).ToList() } });
    chart.Add(lines);

    int deaths = report.DeathsByCause.Values.Sum();
    screen.Q<Label>("deaths").text = deaths.ToString();
    screen.Q<Label>("causes").text = DescribeCauses(report.DeathsByCause);
    screen.Q<Label>("departures").text = report.Departures.ToString();
    screen.Q<Label>("births").text = report.Births.ToString();
    screen.Q<Label>("forest").text = $"{Mathf.RoundToInt(report.ForestLeft * 100f)}%";

    screen.RemoveFromClassList("hidden");
  }

  // The first value is the population at the start, the others are taken at the end of each season
  private static string DescribeSeason(int index)
  {
    if (index == 0)
      return "First day";
    int season = index - 1;
    return $"{(Season)(season % GameCalendar.SeasonsPerYear)}, year {season / GameCalendar.SeasonsPerYear + 1}";
  }

  private static string DescribeCauses(Dictionary<string, int> deathsByCause)
  {
    if (deathsByCause.Count == 0)
      return "Nobody died.";
    return string.Join("\n", deathsByCause.OrderByDescending(cause => cause.Value).Select(cause => $"{cause.Key}: {cause.Value}"));
  }
}
