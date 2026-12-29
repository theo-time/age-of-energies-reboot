using UnityEngine;
using UnityEngine.UIElements;

/// <summary>
/// Short messages about what happens in the village. New ones come in at the bottom and push the others up;
/// each one fades away after a while. The same message twice in a row is counted instead of repeated.
/// </summary>
[RequireComponent(typeof(UIDocument))]
public class VillageLog : MonoBehaviour
{
  [Min(0.1f)]
  [Tooltip("Seconds a message stays before it starts to fade")]
  [SerializeField] private float secondsShown = 6f;

  [Min(1)]
  [Tooltip("Older messages are dropped beyond this number")]
  [SerializeField] private int maxEntries = 7;

  // Same as the transition of .log__entry in Game.uss
  private const long FadeMs = 2000;

  private const string GoodClass = "log__entry--good";
  private const string BadClass = "log__entry--bad";
  private const string FadingClass = "log__entry--fading";

  private class Entry
  {
    public string Text;
    public int Count = 1;
    public Label Label;
    public IVisualElementScheduledItem Fade;
  }

  private VisualElement log;
  private Entry last;

  private Population population;
  private PublicWorks works;
  private Gifts gifts;
  private int lastCollapseDay = -1;
  private GameCalendar calendar;

  void Start()
  {
    log = GetComponent<UIDocument>().rootVisualElement.Q("log");

    population = Population.Instance;
    works = Village.Instance.Works;
    calendar = TimeManager.Instance.Calendar;
    population.Born += OnBorn;
    population.Died += OnDied;
    population.Departed += OnDeparted;
    population.Collapsed += OnCollapsed;
    works.Finished += OnFinished;
    gifts = Village.Instance.Gifts;
    gifts.Given += OnGiven;
    calendar.SeasonStarted += OnSeasonStarted;
  }

  void OnDestroy()
  {
    if (calendar == null)
      return;
    population.Born -= OnBorn;
    population.Died -= OnDied;
    population.Departed -= OnDeparted;
    population.Collapsed -= OnCollapsed;
    works.Finished -= OnFinished;
    gifts.Given -= OnGiven;
    calendar.SeasonStarted -= OnSeasonStarted;
  }

  private void OnBorn(Agent agent) => Add("A new villager was born", GoodClass);
  private void OnDied(Agent agent, string cause) => Add($"A villager died of {cause.ToLower()}", BadClass);
  private void OnDeparted(Agent agent) => Add("A villager left, tired of your rule", BadClass);

  // Once a day at most: in a famine many villagers collapse, some of them several times
  private void OnCollapsed(Agent agent)
  {
    int today = TimeManager.Instance.Calendar.Day;
    if (today == lastCollapseDay)
      return;
    lastCollapseDay = today;
    Add("Villagers collapse, exhausted", BadClass);
  }

  private void OnFinished(BuildingData building) => Add($"The {building.buildingName.ToLower()} is finished", GoodClass);

  private void OnGiven(ResourceType resourceType) =>
    Add($"You gave {(resourceType == ResourceType.Wood ? "wood" : "food")} to every villager", GoodClass);

  private void OnSeasonStarted(Season season)
  {
    Add(season == Season.Winter ? "Winter is here: nothing grows and houses burn wood" : $"{season} begins", null);
  }

  private void Add(string text, string styleClass)
  {
    if (last != null && last.Text == text && !last.Label.ClassListContains(FadingClass))
    {
      last.Count++;
      last.Label.text = $"{text} (x{last.Count})";
      last.Fade.ExecuteLater((long)(secondsShown * 1000f));
      return;
    }

    var label = new Label(text) { pickingMode = PickingMode.Ignore };
    label.AddToClassList("log__entry");
    if (styleClass != null)
      label.AddToClassList(styleClass);
    log.Add(label);
    while (log.childCount > maxEntries)
      log.RemoveAt(0);

    last = new Entry { Text = text, Label = label };
    last.Fade = label.schedule.Execute(() =>
    {
      label.AddToClassList(FadingClass);
      label.schedule.Execute(label.RemoveFromHierarchy).ExecuteLater(FadeMs);
    });
    last.Fade.ExecuteLater((long)(secondsShown * 1000f));
  }
}
