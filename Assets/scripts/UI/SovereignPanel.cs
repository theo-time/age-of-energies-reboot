using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

/// <summary>
/// The player as ruler: shows the state of the village and turns clicks into VillageOrders.
/// It never touches the policy, the store or the villagers directly.
/// </summary>
[RequireComponent(typeof(UIDocument))]
public class SovereignPanel : MonoBehaviour
{
  [Tooltip("Simulation speeds offered to the player, in ticks per second")]
  [SerializeField] private int[] speeds = { 60, 240, 960 };

  [Min(0)]
  [Tooltip("Tiles painted around the mouse when closing land (1 = a 3x3 square)")]
  [SerializeField] private int brushRadius = 1;

  private const long RefreshIntervalMs = 200;

  private Village village;
  private VisualElement screen;
  private Label season, seasonDay, population, loyalty, food, wood, taxValue, closedCount, toolHintText;
  private VisualElement seasonFill, toolHint;
  private VisualElement rule;
  private Button closeArea, openArea, pauseButton, statisticsButton;
  private Button[] speedButtons;
  private SliderInt tax;

  private PaintClosedAreaTool closeTool, openTool;

  private readonly Dictionary<PlaceBuildingTool, Button> buildButtons = new Dictionary<PlaceBuildingTool, Button>();
  private PlaceBuildingTool centerTool;
  private Button centerButton;
  private bool wasFounded;
  private Label works;

  private static readonly DistributionRule[] rules = { DistributionRule.Nobody, DistributionRule.Needy, DistributionRule.Everyone };
  private readonly List<StoreRow> storeRows = new List<StoreRow>();

  // What the ruler decides for one resource of the store
  private class StoreRow
  {
    public ResourceType Resource;
    public string GiftName;
    public Button[] RuleButtons;
    public Button Gift;
    public Label Situation;
  }

  void Start()
  {
    village = Village.Instance;
    closeTool = new PaintClosedAreaTool(village.Orders, true, brushRadius);
    openTool = new PaintClosedAreaTool(village.Orders, false, brushRadius);

    screen = GetComponent<UIDocument>().rootVisualElement;
    season = screen.Q<Label>("season");
    seasonDay = screen.Q<Label>("season-day");
    seasonFill = screen.Q("season-fill");
    population = screen.Q<Label>("population");
    loyalty = screen.Q<Label>("loyalty");
    food = screen.Q<Label>("food");
    wood = screen.Q<Label>("wood");
    taxValue = screen.Q<Label>("tax-value");
    closedCount = screen.Q<Label>("closed-count");
    toolHint = screen.Q("tool-hint");
    toolHintText = screen.Q<Label>("tool-hint-text");

    tax = screen.Q<SliderInt>("tax");
    tax.highValue = Mathf.RoundToInt(village.Orders.MaxTaxRate * 100f);
    tax.RegisterValueChangedCallback(change => { village.Orders.SetTaxRate(change.newValue / 100f); Refresh(); });

    closeArea = screen.Q<Button>("close-area");
    openArea = screen.Q<Button>("open-area");
    closeArea.clicked += () => ToggleTool(closeTool);
    openArea.clicked += () => ToggleTool(openTool);

    works = screen.Q<Label>("works");
    CreateBuildButtons(screen.Q("buildings"));
    CreateStoreRow(screen.Q("store"), ResourceType.Berries, "Food for", "Give food");
    CreateStoreRow(screen.Q("store"), ResourceType.Wood, "Firewood for", "Give wood");
    CreateSpeedButtons(screen.Q("speed"));
    rule = screen.Q("rule");
    statisticsButton = AddButton(screen.Q("developer"), "Stats (F1)", TimeManager.ToggleDebugPanels);
    statisticsButton.AddToClassList("button--last");

    // The camera uses the keyboard: without this, WASD would also move the last control clicked
    screen.Query<VisualElement>().ForEach(element => element.focusable = false);

    MapToolController.Instance.ToolChanged += OnToolChanged;
    PointerOverUI.Register(IsPointerOver);
    screen.schedule.Execute(Refresh).Every(RefreshIntervalMs);
    AskForCenter();
    Refresh();
  }

  // Time waits for the ruler to choose where the village will grow. They can also cancel and let it start without a centre.
  private void AskForCenter()
  {
    if (village.Orders.VillageCenter == null || village.Orders.IsFounded)
      return;
    TimeManager.Instance.IsPaused = true;
    MapToolController.Instance.Select(centerTool);
  }

  private void OnToolChanged()
  {
    if (!wasFounded && village.Orders.IsFounded)
    {
      wasFounded = true;
      TimeManager.Instance.IsPaused = false;
    }
    Refresh();
  }

  void OnDestroy()
  {
    PointerOverUI.Unregister(IsPointerOver);
    if (MapToolController.Instance != null)
      MapToolController.Instance.ToolChanged -= OnToolChanged;
  }

  private void CreateSpeedButtons(VisualElement container)
  {
    pauseButton = AddButton(container, "Pause", () => TimeManager.Instance.IsPaused = !TimeManager.Instance.IsPaused);

    speedButtons = new Button[speeds.Length];
    for (int i = 0; i < speeds.Length; i++)
    {
      int speed = speeds[i];
      speedButtons[i] = AddButton(container, $"x{speed / speeds[0]}", () =>
      {
        TimeManager.Instance.IsPaused = false;
        TimeManager.Instance.SetTargetTicksPerSecond(speed);
      });
    }
    speedButtons[speeds.Length - 1].AddToClassList("button--last");
  }

  private void CreateStoreRow(VisualElement container, ResourceType resource, string title, string giftName)
  {
    var row = new StoreRow { Resource = resource, GiftName = giftName, RuleButtons = new Button[rules.Length] };

    var header = new VisualElement();
    header.AddToClassList("section__header");
    header.AddToClassList("store__header");
    header.Add(new Label(title));
    row.Situation = new Label();
    row.Situation.AddToClassList("caption");
    header.Add(row.Situation);
    container.Add(header);

    var buttons = new VisualElement();
    buttons.AddToClassList("tabs");
    container.Add(buttons);
    for (int i = 0; i < rules.Length; i++)
    {
      DistributionRule rule = rules[i];
      string text = rule == DistributionRule.Nobody ? "Nobody" : rule == DistributionRule.Needy ? "The needy" : "Everyone";
      row.RuleButtons[i] = AddButton(buttons, text, () => village.Orders.SetDistribution(resource, rule));
      row.RuleButtons[i].AddToClassList("tab");
    }
    row.RuleButtons[rules.Length - 1].AddToClassList("button--last");

    row.Gift = AddButton(container, giftName, () => village.Orders.Give(resource));
    row.Gift.AddToClassList("button--last");
    storeRows.Add(row);
  }

  private void RefreshStoreRow(StoreRow row)
  {
    DistributionRule current = village.Policy.GetDistribution(row.Resource);
    for (int i = 0; i < rules.Length; i++)
      row.RuleButtons[i].EnableInClassList("button--on", rules[i] == current);

    int daysToWait = village.Orders.GetDaysBeforeGift(row.Resource);
    row.Gift.text = daysToWait > 0
      ? $"{row.GiftName}: again in {daysToWait} {(daysToWait == 1 ? "day" : "days")}"
      : $"{row.GiftName} to all ({village.Orders.GetGiftCost(row.Resource)})";
    row.Gift.SetEnabled(village.Orders.CanGive(row.Resource));

    int inNeed = Population.Instance.GetAgents().Count(row.Resource == ResourceType.Wood
      ? agent => agent.IsInTheCold()
      : agent => agent.hunger >= agent.StoreMealHungerThreshold);
    row.Situation.text = $"{inNeed} {(row.Resource == ResourceType.Wood ? "cold" : "hungry")}";
    row.Situation.EnableInClassList("value--danger", inNeed > 0);
  }

  private void CreateBuildButtons(VisualElement container)
  {
    centerTool = new PlaceBuildingTool(village.Orders, village.Orders.VillageCenter);
    centerButton = AddButton(container, "Village centre", () => ToggleTool(centerTool));
    centerButton.AddToClassList("button--last");
    centerButton.AddToClassList("build-row");

    foreach (BuildingData building in village.Orders.AvailableBuildings)
    {
      var tool = new PlaceBuildingTool(village.Orders, building);
      var row = new VisualElement();
      row.AddToClassList("build-row");
      buildButtons[tool] = AddButton(row, building.buildingName, () => ToggleTool(tool));

      var cost = new Label($"{building.GetCost(ResourceType.Wood)} wood");
      cost.AddToClassList("caption");
      row.Add(cost);
      container.Add(row);
    }
  }

  private Button AddButton(VisualElement container, string text, System.Action onClick)
  {
    var button = new Button(() => { onClick(); Refresh(); }) { text = text };
    button.AddToClassList("button");
    container.Add(button);
    return button;
  }

  private void ToggleTool(MapTool tool)
  {
    MapToolController tools = MapToolController.Instance;
    tools.Select(tools.ActiveTool == tool ? null : tool);
  }

  // Reads everything from the simulation, so the panel is right even when something else gave the order
  private void Refresh()
  {
    TimeManager time = TimeManager.Instance;
    GameCalendar calendar = time.Calendar;

    season.text = $"{calendar.Season}, year {calendar.Year}";
    seasonDay.text = $"Day {calendar.DayOfSeason} of {calendar.DaysPerSeason}";
    float seasonProgress = (calendar.DayOfSeason - 1 + calendar.DayProgress01) / calendar.DaysPerSeason;
    seasonFill.style.width = Length.Percent(seasonProgress * 100f);
    seasonFill.EnableInClassList("season__fill--winter", calendar.Season == Season.Winter);

    population.text = Population.Instance.populationSize.ToString();

    float averageLoyalty = Population.Instance.GetAverageLoyalty();
    loyalty.text = Mathf.RoundToInt(averageLoyalty).ToString();
    loyalty.EnableInClassList("value--danger", averageLoyalty < village.Orders.DisobedienceThreshold);

    int foodAmount = village.Store.GetAmount(ResourceType.Berries);
    food.text = $"{foodAmount} / {village.Store.GetCapacity(ResourceType.Berries)}";
    food.EnableInClassList("value--danger", foodAmount == 0);
    wood.text = village.Store.GetAmount(ResourceType.Wood).ToString();

    int taxPercent = Mathf.RoundToInt(village.Policy.TaxRate * 100f);
    tax.SetValueWithoutNotify(taxPercent);
    taxValue.text = $"{taxPercent}%";
    closedCount.text = $"{village.Policy.ClosedTileCount} tiles closed";

    MapTool activeTool = MapToolController.Instance.ActiveTool;
    closeArea.EnableInClassList("button--on", activeTool == closeTool);
    openArea.EnableInClassList("button--on", activeTool == openTool);
    foreach (var entry in buildButtons)
    {
      entry.Value.EnableInClassList("button--on", activeTool == entry.Key);
      entry.Value.SetEnabled(activeTool == entry.Key || village.Store.HasResources(entry.Key.Building.GetCostDictionary()));
    }
    centerButton.EnableInClassList("button--on", activeTool == centerTool);
    centerButton.EnableInClassList("hidden", village.Orders.IsFounded);
    storeRows.ForEach(RefreshStoreRow);
    works.text = DescribeWorks();
    works.EnableInClassList("hidden", works.text == "");

    toolHint.EnableInClassList("hidden", activeTool == null);
    toolHintText.text = activeTool?.Hint ?? "";

    // The developer statistics take the same place on screen
    rule.EnableInClassList("hidden", TimeManager.ShowDebugPanels);
    statisticsButton.EnableInClassList("button--on", TimeManager.ShowDebugPanels);

    pauseButton.EnableInClassList("button--on", time.IsPaused);
    for (int i = 0; i < speeds.Length; i++)
      speedButtons[i].EnableInClassList("button--on", !time.IsPaused && time.targetTicksPerSecond == speeds[i]);
  }

  private string DescribeWorks()
  {
    var lines = village.Works.OpenSites.Select(
      site => $"{site.TargetData.buildingName} under construction: {Mathf.FloorToInt(site.Progress * 100f)}%").ToList();

    int places = village.Works.Workplaces.Sum(workplace => workplace.Places);
    if (places > 0)
      lines.Add($"Farm workers: {village.Works.Workplaces.Sum(workplace => workplace.WorkerCount)} of {places}");
    return string.Join("\n", lines);
  }

  private bool IsPointerOver()
  {
    Vector2 mouse = Input.mousePosition;
    Vector2 panelPosition = RuntimePanelUtils.ScreenToPanel(screen.panel, new Vector2(mouse.x, Screen.height - mouse.y));
    return screen.panel.Pick(panelPosition) != null;
  }
}
