using UnityEngine;

/// <summary>
/// Shows the season on the map, tile by tile: leaves turn in autumn, snow covers everything in the first days of winter
/// and melts in the first days of spring.
/// Rendering only: it reads the calendar and the simulation never asks it anything.
/// </summary>
public class SnowCover : MonoBehaviour
{
  [Range(0.01f, 1f)]
  [Tooltip("Share of the season for the snow to cover, or leave, the whole map")]
  [SerializeField] private float seasonShareToCover = 0.13f;

  [Range(0.01f, 1f)]
  [Tooltip("Share of the autumn for the leaves of the whole map to turn")]
  [SerializeField] private float autumnShareToTurn = 0.6f;

  // The ground is redrawn at each step, not at each frame
  private const int Steps = 40;

  private GameCalendar calendar;
  private float shownCover;
  private float shownLeaves;

  void Start()
  {
    calendar = TimeManager.Instance.Calendar;
  }

  void Update()
  {
    float daysIntoSeason = calendar.DayOfSeason - 1 + calendar.DayProgress01;
    float cover = Mathf.Round(GetCover(calendar.Season, calendar.Year, daysIntoSeason, seasonShareToCover * calendar.DaysPerSeason) * Steps) / Steps;
    float leaves = Mathf.Round(GetAutumnLeaves(calendar.Season, daysIntoSeason, autumnShareToTurn * calendar.DaysPerSeason) * Steps) / Steps;
    if (cover == shownCover && leaves == shownLeaves)
      return;
    shownCover = cover;
    shownLeaves = leaves;
    foreach (Tile tile in GridEnvironment.Instance.GetAllTiles())
    {
      float turn = GetTurn(tile.GridPosition);
      tile.SetSnowy(turn < cover);
      tile.SetAutumnLeaves(turn < leaves);
    }
  }

  /// <summary>Share of the trees in autumn colours, 0 to 1. They keep them until the snow covers them.</summary>
  public static float GetAutumnLeaves(Season season, float daysIntoSeason, float daysToTurn)
  {
    if (season == Season.Winter)
      return 1f;
    return season == Season.Autumn ? Mathf.Clamp01(daysIntoSeason / daysToTurn) : 0f;
  }

  /// <summary>Share of the map under snow, 0 to 1.</summary>
  /// <param name="daysIntoSeason">Days since the season started, with decimals</param>
  public static float GetCover(Season season, int year, float daysIntoSeason, float daysToCover)
  {
    float progress = Mathf.Clamp01(daysIntoSeason / daysToCover);
    if (season == Season.Winter)
      return progress;
    // The first spring of the game follows no winter
    return season == Season.Spring && year > 1 ? 1f - progress : 0f;
  }

  // When the season reaches a tile, 0 to 1 (excluded). Always the same for a tile, and unrelated to its neighbours.
  private static float GetTurn(Vector2Int position)
  {
    uint hash = (uint)(position.x * 73856093) ^ (uint)(position.y * 19349663);
    hash = (hash ^ (hash >> 13)) * 1274126177u;
    return (hash ^ (hash >> 16)) % 1000u / 1000f;
  }
}
