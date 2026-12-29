using UnityEngine;

/// <summary>
/// Covers the ground with snow, tile by tile, in the first days of winter, and melts it in the first days of spring.
/// Rendering only: it reads the calendar and the simulation never asks it anything.
/// </summary>
public class SnowCover : MonoBehaviour
{
  [Range(0.01f, 1f)]
  [Tooltip("Share of the season for the snow to cover, or leave, the whole map")]
  [SerializeField] private float seasonShareToCover = 0.13f;

  // The ground is redrawn at each step, not at each frame
  private const int Steps = 40;

  private GameCalendar calendar;
  private float shownCover;

  void Start()
  {
    calendar = TimeManager.Instance.Calendar;
  }

  void Update()
  {
    float cover = GetCover(calendar.Season, calendar.Year, calendar.DayOfSeason - 1 + calendar.DayProgress01, seasonShareToCover * calendar.DaysPerSeason);
    cover = Mathf.Round(cover * Steps) / Steps;
    if (cover == shownCover)
      return;
    shownCover = cover;
    foreach (Tile tile in GridEnvironment.Instance.GetAllTiles())
      tile.SetSnowy(GetTurn(tile.GridPosition) < cover);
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

  // When a tile gets its snow, 0 to 1 (excluded). Always the same for a tile, and unrelated to its neighbours.
  private static float GetTurn(Vector2Int position)
  {
    uint hash = (uint)(position.x * 73856093) ^ (uint)(position.y * 19349663);
    hash = (hash ^ (hash >> 13)) * 1274126177u;
    return (hash ^ (hash >> 16)) % 1000u / 1000f;
  }
}
