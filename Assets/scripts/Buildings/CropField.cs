using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The farm: cleared land that two workers tend in spring and summer, and that feeds the common store in autumn.
/// (FarmHouse is the villagers' home, not this.)
/// </summary>
public class CropField : Workplace
{
  [SerializeField] private GameConfig config;

  [Header("Look of a tile")]
  [SerializeField] private Sprite bareSoil;
  [SerializeField] private Sprite sprouts;
  [SerializeField] private Sprite grown;
  [SerializeField] private Sprite ripe;

  // From this share of the work on, the next look is shown
  private const float SproutsGrowth = 0.1f;
  private const float GrownGrowth = 0.6f;

  private Crop crop;
  private GameCalendar calendar;
  private CommonStore store;
  private Production production;
  private float workPerBrainTick;

  private List<Tile> land;
  private readonly List<SpriteRenderer> landRenderers = new List<SpriteRenderer>();

  public Crop Crop => crop;

  private bool IsGrowingSeason => calendar.Season == Season.Spring || calendar.Season == Season.Summer;

  public override void Initialize(Tile tile, BuildingData buildingData)
  {
    base.Initialize(tile, buildingData);
    land = GridEnvironment.Instance.GetFootprint(tile, buildingData.FootprintRadius);
    foreach (Tile landTile in land)
      landRenderers.Add(CreateLandRenderer(landTile));
  }

  public override void Open(CommonStore store, Production production)
  {
    this.store = store;
    this.production = production;
    crop = new Crop(config.farm.foodPerHarvest, config.farm.workers);
    SetPlaces(config.farm.workers);

    calendar = TimeManager.Instance.Calendar;
    workPerBrainTick = config.agent.brainTickRate / (config.farm.workDaysPerWorker * calendar.TicksPerDay);
    calendar.SeasonStarted += OnSeasonStarted;
    calendar.DayStarted += OnDayStarted;
    UpdateLook();
  }

  void OnDestroy()
  {
    if (calendar == null)
      return;
    calendar.SeasonStarted -= OnSeasonStarted;
    calendar.DayStarted -= OnDayStarted;
  }

  protected override bool HasWork(int place) => IsGrowingSeason && crop.NeedsWork(place);

  protected override void Work(int place) => crop.Tend(place, workPerBrainTick);

  // Workers go over the whole field, one tile a day, and never share a tile
  protected override Tile GetWorkTile(int place) => land[(calendar.Day + place * land.Count / Places) % land.Count];

  private void OnSeasonStarted(Season season)
  {
    if (season == Season.Autumn)
      crop.Ripen();
    else if (season == Season.Winter)
      crop.Clear();
  }

  private void OnDayStarted(int day)
  {
    // Spread over the season, so that a full store has time to make room
    if (calendar.Season == Season.Autumn)
      crop.BringIn((float)calendar.DayOfSeason / calendar.DaysPerSeason, StoreHarvest);
    UpdateLook();
  }

  private int StoreHarvest(int food)
  {
    int accepted = store.Deposit(ResourceType.Berries, food);
    production.Record(ResourceType.Berries, accepted);
    return accepted;
  }

  private void UpdateLook()
  {
    Sprite look = GetLook();
    foreach (SpriteRenderer landRenderer in landRenderers)
      landRenderer.sprite = look;
  }

  private Sprite GetLook()
  {
    if (calendar.Season == Season.Autumn)
      return crop.Remaining > 0 ? ripe : bareSoil;
    if (crop.Growth < SproutsGrowth)
      return bareSoil;
    return crop.Growth < GrownGrowth ? sprouts : grown;
  }

  private SpriteRenderer CreateLandRenderer(Tile landTile)
  {
    var landObject = new GameObject($"Land_{landTile.GridPosition.x}_{landTile.GridPosition.y}");
    landObject.transform.SetParent(transform, false);
    landObject.transform.position = landTile.transform.position;
    var landRenderer = landObject.AddComponent<SpriteRenderer>();
    landRenderer.sprite = bareSoil;
    landRenderer.sortingLayerName = "Ground";
    landRenderer.sortingOrder = IsometricUtils.CalculateSortingOrder(landTile.transform.position) + 1;
    return landRenderer;
  }
}
