using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

/// <summary>
/// How the village is doing: bars for today, curves for the whole game. Only reads StatisticsManager.
/// To add a curve or a tab, add it to the charts below.
/// </summary>
[RequireComponent(typeof(UIDocument))]
public class VillagePanel : MonoBehaviour
{
  private const long RefreshIntervalMs = 200;

  // Below this share, the bar of a good thing turns red. The same for a bad thing above it.
  private const float AlarmingShare = 0.4f;

  private class ChartPage
  {
    public string Tab;
    public string Caption;
    public float FixedTop;
    public LineChart.Series[] Lines;
  }

  private class Bar
  {
    public VisualElement Fill;
    public Label Value;
  }

  private ChartPage[] pages;
  private Button[] tabs;
  private ChartPage shown;
  private int shownDays;

  private VisualElement screen, village;
  private LineChart chart;
  private Bar energy, health, homeless;
  private Label births;

  void Start()
  {
    screen = GetComponent<UIDocument>().rootVisualElement.Q("village-screen");
    village = screen.Q("village");
    births = screen.Q<Label>("births-hint");

    VisualElement bars = screen.Q("bars");
    energy = AddBar(bars, "Energy");
    health = AddBar(bars, "Health");
    homeless = AddBar(bars, "Homeless");

    pages = CreatePages(StatisticsManager.Instance.History);
    GameCalendar calendar = TimeManager.Instance.Calendar;
    chart = new LineChart(calendar.DaysPerYear, day => DescribeDay(calendar, day));
    screen.Q("history").Add(chart);
    CreateTabs(screen.Q("tabs"));

    // The camera uses the keyboard, see SovereignPanel
    screen.Query<VisualElement>().ForEach(element => element.focusable = false);

    Select(0);
    screen.schedule.Execute(Refresh).Every(RefreshIntervalMs);
  }

  private static ChartPage[] CreatePages(VillageHistory history)
  {
    LineChart.Series Line(string name, VillageMetric metric, Color color, string unit = "") =>
      new LineChart.Series { Name = name, Values = history.Get(metric), Color = color, Unit = unit };

    return new[]
    {
      new ChartPage { Tab = "People", Caption = $"Births and losses of the last {VillageHistory.PopulationWindow} days", Lines = new[] {
        Line("Villagers", VillageMetric.Villagers, LineChart.Amber),
        Line("Born", VillageMetric.RecentBirths, LineChart.Green),
        Line("Lost", VillageMetric.RecentLosses, LineChart.Blue) } },
      new ChartPage { Tab = "Health", Caption = "Average of all villagers", FixedTop = 100f, Lines = new[] {
        Line("Energy", VillageMetric.Energy, LineChart.Amber, "%"),
        Line("Health", VillageMetric.Health, LineChart.Green, "%"),
        Line("Homeless", VillageMetric.Homeless, LineChart.Blue, "%") } },
      new ChartPage { Tab = "Output", Caption = "Gathered and harvested per day", Lines = new[] {
        Line("Food", VillageMetric.FoodPerDay, LineChart.Amber),
        Line("Wood", VillageMetric.WoodPerDay, LineChart.Blue) } },
      new ChartPage { Tab = "Store", Caption = "In the common store", Lines = new[] {
        Line("Food", VillageMetric.FoodStored, LineChart.Amber),
        Line("Wood", VillageMetric.WoodStored, LineChart.Blue) } },
      new ChartPage { Tab = "Land", Caption = "Left on the land, compared with the first day", FixedTop = 100f, Lines = new[] {
        Line("Berries", VillageMetric.FoodOnLand, LineChart.Amber, "%"),
        Line("Forest", VillageMetric.WoodOnLand, LineChart.Green, "%") } }
    };
  }

  private static string DescribeDay(GameCalendar calendar, int day)
  {
    int seasons = day / calendar.DaysPerSeason;
    return $"{(Season)(seasons % GameCalendar.SeasonsPerYear)} of year {seasons / GameCalendar.SeasonsPerYear + 1}, day {day % calendar.DaysPerSeason + 1}";
  }

  private void CreateTabs(VisualElement container)
  {
    tabs = new Button[pages.Length];
    for (int i = 0; i < pages.Length; i++)
    {
      int index = i;
      tabs[i] = new Button(() => Select(index)) { text = pages[i].Tab };
      tabs[i].AddToClassList("button");
      tabs[i].AddToClassList("tab");
      container.Add(tabs[i]);
    }
    tabs[pages.Length - 1].AddToClassList("button--last");
  }

  private void Select(int index)
  {
    shown = pages[index];
    for (int i = 0; i < tabs.Length; i++)
      tabs[i].EnableInClassList("button--on", i == index);
    chart.Show(shown.Caption, shown.Lines, shown.FixedTop);
    Refresh();
  }

  private static Bar AddBar(VisualElement container, string name)
  {
    var row = new VisualElement();
    row.AddToClassList("bar");
    var label = new Label(name);
    label.AddToClassList("bar__name");
    row.Add(label);
    var track = new VisualElement();
    track.AddToClassList("bar__track");
    row.Add(track);
    var bar = new Bar { Fill = new VisualElement(), Value = new Label() };
    bar.Fill.AddToClassList("bar__fill");
    track.Add(bar.Fill);
    bar.Value.AddToClassList("bar__value");
    row.Add(bar.Value);
    container.Add(row);
    return bar;
  }

  private static void SetBar(Bar bar, float share, bool isAlarming)
  {
    bar.Fill.style.width = Length.Percent(share * 100f);
    bar.Fill.EnableInClassList("bar__fill--danger", isAlarming);
    bar.Value.text = $"{Mathf.RoundToInt(share * 100f)}%";
  }

  private void Refresh()
  {
    // The developer statistics take the same place on screen
    village.EnableInClassList("hidden", TimeManager.ShowDebugPanels);

    AgentStatistics villagers = StatisticsManager.Instance.LatestSnapshot?.agents;
    if (villagers != null)
    {
      float energyShare = villagers.count > 0 ? 1f - villagers.exhaustionAverage : 0f;
      SetBar(energy, energyShare, energyShare < AlarmingShare);
      SetBar(health, villagers.healthAverage, villagers.healthAverage < AlarmingShare);
      SetBar(homeless, villagers.homelessnessAverage, villagers.homelessnessAverage > AlarmingShare);
      births.text = $"{villagers.fertileCount} of {villagers.count} eat enough to have children";
    }

    int days = StatisticsManager.Instance.History.DayCount;
    if (days == shownDays)
      return;
    shownDays = days;
    chart.Refresh();
  }
}
