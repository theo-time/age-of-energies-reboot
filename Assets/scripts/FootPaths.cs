using UnityEngine;

/// <summary>
/// Shows paths where villagers often walk. They fade when nobody uses them any more.
/// Rendering only: it looks at where villagers are, and the simulation never asks it anything.
/// </summary>
[DefaultExecutionOrder(200)] // Once the map is there
public class FootPaths : MonoBehaviour
{
  [Min(1)]
  [Tooltip("Steps on a tile before its grass gives way")]
  [SerializeField] private float stepsToPath = 8f;

  [Min(0)]
  [Tooltip("The grass grows back when fewer steps than this still show")]
  [SerializeField] private float stepsToGrass = 4f;

  [Range(0f, 0.99f)]
  [Tooltip("Share of the steps that still shows a day later. With 0.8, 2 steps a day are enough in the long run to make a path from 8 steps.")]
  [SerializeField] private float keptPerDay = 0.8f;

  private GroundWear wear;
  private int ticksPerStep;

  void Start()
  {
    Vector2Int size = Vector2Int.zero;
    foreach (Tile tile in GridEnvironment.Instance.GetAllTiles())
      size = Vector2Int.Max(size, tile.GridPosition + Vector2Int.one);

    wear = new GroundWear(size.x, size.y, stepsToPath, stepsToGrass, keptPerDay);
    wear.Changed += (position, isPath) => GridEnvironment.Instance.GetTile(position).SetTrodden(isPath);
    // One step is one tile
    ticksPerStep = Mathf.Max(1, Mathf.RoundToInt(1f / TimeManager.Instance.Rates.WalkPerTick));
    TimeManager.Instance.OnSimulationTick += OnSimulationTick;
    TimeManager.Instance.Calendar.DayStarted += OnDayStarted;
  }

  void OnDestroy()
  {
    if (TimeManager.Instance == null)
      return;
    TimeManager.Instance.OnSimulationTick -= OnSimulationTick;
    TimeManager.Instance.Calendar.DayStarted -= OnDayStarted;
  }

  private void OnSimulationTick(long tick)
  {
    if (tick % ticksPerStep != 0)
      return;
    foreach (Agent agent in Population.Instance.GetAgents())
    {
      if (agent.IsMoving && agent.currentTile != null)
        wear.AddStep(agent.currentTile.GridPosition);
    }
  }

  private void OnDayStarted(int day) => wear.EndDay();
}
