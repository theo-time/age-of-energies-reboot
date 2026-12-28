using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

/// <summary>
/// Tells how the game ended, and why, and offers a new one. Hidden until GameSession ends the game.
/// </summary>
[RequireComponent(typeof(UIDocument))]
public class EndScreen : MonoBehaviour
{
  private VisualElement screen;

  void Start()
  {
    screen = GetComponent<UIDocument>().rootVisualElement.Q("end-screen");
    screen.Q<Button>("restart").clicked += GameSession.Instance.Restart;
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

  private void Show(GameReport report)
  {
    MapToolController.Instance.Select(null);

    bool won = report.Outcome == GameOutcome.Won;
    int lastPopulation = report.PopulationBySeason[report.PopulationBySeason.Count - 1];
    screen.Q<Label>("outcome").text = won ? $"The village lived through {report.EndYear} years" : "The village is gone";
    screen.Q<Label>("summary").text = won
      ? $"{lastPopulation} {(lastPopulation == 1 ? "villager lives" : "villagers live")} there today."
      : $"The last villager was lost in {report.EndSeason.ToString().ToLower()} of year {report.EndYear}.";

    VisualElement chart = screen.Q("chart");
    chart.Clear();
    chart.Add(new PopulationChart(report.PopulationBySeason));

    int deaths = report.DeathsByCause.Values.Sum();
    screen.Q<Label>("deaths").text = deaths.ToString();
    screen.Q<Label>("causes").text = DescribeCauses(report.DeathsByCause);
    screen.Q<Label>("departures").text = report.Departures.ToString();
    screen.Q<Label>("births").text = report.Births.ToString();
    screen.Q<Label>("forest").text = $"{Mathf.RoundToInt(report.ForestLeft * 100f)}%";

    screen.RemoveFromClassList("hidden");
  }

  private static string DescribeCauses(Dictionary<string, int> deathsByCause)
  {
    if (deathsByCause.Count == 0)
      return "Nobody died.";
    return string.Join("\n", deathsByCause.OrderByDescending(cause => cause.Value).Select(cause => $"{cause.Key}: {cause.Value}"));
  }
}
