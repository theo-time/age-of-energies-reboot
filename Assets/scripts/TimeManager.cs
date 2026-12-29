using UnityEngine;
using System;
using System.Collections.Generic;

[DefaultExecutionOrder(0)]
public class TimeManager : MonoBehaviour
{

  public static TimeManager Instance { get; private set; }

  [SerializeField] private GameConfig config;

  [Header("Simulation")]
  [Min(1)] public int targetTicksPerSecond = 60;
  [Min(1)] private int maxTargetTicksPerSecond = 10000;
  [Range(0.1f, 1f)] private float simulationBudgetRatio = 0.8f;
  [Min(0.25f)] public float minSimulationBudgetMs = 1f;

  [Header("Rendering")]
  [Min(1)] public int renderFpsCap = 60;
  [Min(1)] private int maxRenderFpsCap = 60;

  [Header("Safety")]
  [Min(0.01f)] public float maxFrameDeltaSeconds = 0.25f;
  [Min(0.1f)] public float maxBacklogSeconds = 1f;

  public long totalTicks { get; private set; }
  public long droppedTicks { get; private set; }
  public long budgetLimitedFrames { get; private set; }
  // Days, seasons and years. Available from Awake on.
  public GameCalendar Calendar { get; private set; }
  // The settings in amounts per tick. Available from Awake on.
  public SimulationRates Rates { get; private set; }
  public float currentTicksPerSecond { get; private set; }
  public float currentFramesPerSecond { get; private set; }
  public float simulationBacklogSeconds => tickAccumulator;

  public event Action<long> OnSimulationTick;

  /// <summary>Stops the simulation. The camera and the interface keep working.</summary>
  public bool IsPaused { get; set; }

  // The debug panels (this one and StatisticsManager's) are toggled together with F1
  public static bool ShowDebugPanels { get; private set; }
  private static readonly Rect debugUIRect = new Rect(10, 10, 280, 600);

  private float tickAccumulator;
  private float fpsSampleTimer;
  private float tpsSampleTimer;
  private int fpsSampleFrames;
  private int tpsSampleTicks;

  private List<Agent> agents;

  void Awake()
  {
    if (Instance != null) Destroy(gameObject);
    else Instance = this;

    if (config == null)
      Debug.LogError("TimeManager: GameConfig is not assigned!");
    Calendar = new GameCalendar(config.calendar.ticksPerDay, config.calendar.daysPerSeason);
    Rates = new SimulationRates(config);
    config.Changed += Rates.Refresh;

    ApplyRenderCap();
  }

  void OnDestroy()
  {
    config.Changed -= Rates.Refresh;
    PointerOverUI.Unregister(IsMouseOverDebugPanel);
  }

  private static bool IsMouseOverDebugPanel()
  {
    // Input.mousePosition starts at the bottom, GUI coordinates at the top
    Vector2 mouse = Input.mousePosition;
    return ShowDebugPanels && debugUIRect.Contains(new Vector2(mouse.x, Screen.height - mouse.y));
  }

  public static void ToggleDebugPanels()
  {
    ShowDebugPanels = !ShowDebugPanels;
  }

  void Start()
  {
    ShowDebugPanels = config.debug.showDebugPanels;
    PointerOverUI.Register(IsMouseOverDebugPanel);

    // Initialize agents after all Awake() calls have completed
    if (Population.Instance != null)
    {
      agents = Population.Instance.GetAgents();
    }
    else
    {
      Debug.LogError("TimeManager: Population.Instance is null in Start(). Make sure Population MonoBehaviour exists in scene.");
    }
  }

  void OnValidate()
  {
    targetTicksPerSecond = Mathf.Clamp(targetTicksPerSecond, 1, Mathf.Max(1, maxTargetTicksPerSecond));
    maxTargetTicksPerSecond = Mathf.Max(1, maxTargetTicksPerSecond);
    simulationBudgetRatio = Mathf.Clamp(simulationBudgetRatio, 0.1f, 1f);
    minSimulationBudgetMs = Mathf.Max(0.25f, minSimulationBudgetMs);
    renderFpsCap = Mathf.Max(1, renderFpsCap);
    maxRenderFpsCap = Mathf.Max(1, maxRenderFpsCap);
    renderFpsCap = Mathf.Clamp(renderFpsCap, 1, maxRenderFpsCap);
    maxFrameDeltaSeconds = Mathf.Max(0.01f, maxFrameDeltaSeconds);
    maxBacklogSeconds = Mathf.Max(0.1f, maxBacklogSeconds);

    ApplyRenderCap();
  }

  void ApplyRenderCap()
  {
    // targetFrameRate is only enforced when vSync is disabled.
    QualitySettings.vSyncCount = 0;
    Application.targetFrameRate = renderFpsCap;
  }

  public void SetTargetTicksPerSecond(int newTargetTicksPerSecond)
  {
    targetTicksPerSecond = Mathf.Clamp(newTargetTicksPerSecond, 1, maxTargetTicksPerSecond);
  }

  void Update()
  {
    if (Input.GetKeyDown(KeyCode.F1))
      ToggleDebugPanels();

    // Safety check: don't run simulation if agents list not initialized yet
    if (agents == null)
    {
      return;
    }

    double updateStartTime = Time.realtimeSinceStartupAsDouble;
    float delta = Time.unscaledDeltaTime;

    fpsSampleFrames++;
    fpsSampleTimer += delta;
    tpsSampleTimer += delta;

    int clampedTargetTicksPerSecond = Mathf.Clamp(targetTicksPerSecond, 1, maxTargetTicksPerSecond);
    int targetTicksThisFrame = Mathf.Max(1, Mathf.CeilToInt(clampedTargetTicksPerSecond * delta));

    // Use ACTUAL frame time for budget, not theoretical target frame time
    // float targetFrameDurationSeconds = 1f / Mathf.Max(1, renderFpsCap);
    float simulationBudgetSeconds = 1f / renderFpsCap * simulationBudgetRatio;

    int ticksProcessedThisFrame = 0;
    while (!IsPaused && ticksProcessedThisFrame < targetTicksThisFrame)
    {

      double elapsed = Time.realtimeSinceStartupAsDouble - updateStartTime;
      if (elapsed >= simulationBudgetSeconds)
      {
        budgetLimitedFrames++;
        break;
      }

      RunSimulationTick();
      ticksProcessedThisFrame++;
    }

    if (fpsSampleTimer >= 0.5f)
    {
      currentFramesPerSecond = fpsSampleFrames / fpsSampleTimer;
      fpsSampleFrames = 0;
      fpsSampleTimer = 0f;
    }

    if (tpsSampleTimer >= 0.5f)
    {
      currentTicksPerSecond = tpsSampleTicks / tpsSampleTimer;
      tpsSampleTicks = 0;
      tpsSampleTimer = 0f;
    }
  }

  /// <summary>
  /// Runs ticks immediately, whatever the target speed. For tests and unattended balance runs.
  /// </summary>
  public void RunTicks(int count)
  {
    for (int i = 0; i < count; i++)
      RunSimulationTick();
  }

  void RunSimulationTick()
  {
    totalTicks++;
    tpsSampleTicks++;

    Calendar.Advance(totalTicks);

    for (int i = 0; i < agents.Count; i++)
    {
      agents[i].SimTick();
    }

    OnSimulationTick?.Invoke(totalTicks);
  }

  void OnGUI()
  {
    if (!ShowDebugPanels)
      return;

    GUIStyle style = new GUIStyle(GUI.skin.label);
    style.fontSize = 16;
    style.normal.textColor = Color.white;

    GUIStyle sectionStyle = new GUIStyle(style);
    sectionStyle.fontStyle = FontStyle.Bold;

    GUIStyle sliderValueStyle = new GUIStyle(style);
    sliderValueStyle.alignment = TextAnchor.MiddleRight;

    // Build dynamic lines list including death causes
    var linesList = new System.Collections.Generic.List<string>
    {
      $"Target TPS: {targetTicksPerSecond}",
      $"Actual TPS: {currentTicksPerSecond:F1}",
      $"Render FPS cap: {renderFpsCap}",
      $"Actual FPS: {currentFramesPerSecond:F1}",
      $"Total Ticks: {totalTicks}",
      $"Year {Calendar.Year}, {Calendar.Season}, day {Calendar.DayOfSeason}/{Calendar.DaysPerSeason}",
      $"Total days: {Calendar.Day} ({Calendar.DayProgress01 * 100f:F1}%)",
      $"Budget-Limited Frames: {budgetLimitedFrames}",
      $"Population: {(Population.Instance == null ? 0 : Population.Instance.populationSize)}",
      $"Dead Agents: {(Population.Instance == null ? 0 : Population.Instance.deadAgents)}",
      $"Departed Agents: {(Population.Instance == null ? 0 : Population.Instance.departedAgents)}",
    };

    // Add death causes breakdown if any agents have died
    if (Population.Instance != null && Population.Instance.deadAgents > 0)
    {
      foreach (var kvp in Population.Instance.causesOfDeathCount)
      {
        linesList.Add($"  - {kvp.Key}: {kvp.Value}");
      }
    }

    string[] lines = linesList.ToArray();

    Rect boxRect = debugUIRect;

    // Draw slightly transparent dark background
    GUI.color = new Color(0f, 0f, 0f, 0.85f);
    GUI.DrawTexture(boxRect, Texture2D.whiteTexture);
    GUI.color = Color.white;

    GUILayout.BeginArea(boxRect);
    GUILayout.Label("Runtime Controls", sectionStyle);

    GUILayout.Label("Target TPS", style);
    GUILayout.BeginHorizontal();
    int previousTargetTicksPerSecond = targetTicksPerSecond;

    // Exponential slider with power curve: TPS = min + (max - min) * slider^3
    // This puts 60 TPS at roughly 1/4 of the slider, then grows exponentially
    float minTPS = 1f;
    float maxTPS = Mathf.Max(1, maxTargetTicksPerSecond); // Ensure we use current maxTargetTicksPerSecond
    float currentSliderValue = Mathf.Pow((targetTicksPerSecond - minTPS) / (maxTPS - minTPS), 1f / 3f);
    float newSliderValue = GUILayout.HorizontalSlider(currentSliderValue, 0f, 1f, GUILayout.Width(120));
    int sliderTargetTicksPerSecond = Mathf.RoundToInt(minTPS + (maxTPS - minTPS) * Mathf.Pow(newSliderValue, 3f));

    SetTargetTicksPerSecond(sliderTargetTicksPerSecond);
    GUILayout.Label(targetTicksPerSecond.ToString(), sliderValueStyle, GUILayout.Width(50));
    GUILayout.EndHorizontal();

    if (targetTicksPerSecond != previousTargetTicksPerSecond)
    {
      // Keep backlog bounded when jumping to a much lower TPS.
      tickAccumulator = Mathf.Min(tickAccumulator, maxBacklogSeconds);
    }

    GUILayout.Label("Target FPS Cap", style);
    GUILayout.BeginHorizontal();
    int previousRenderFpsCap = renderFpsCap;
    renderFpsCap = Mathf.RoundToInt(GUILayout.HorizontalSlider(renderFpsCap, 1, maxRenderFpsCap, GUILayout.Width(120)));
    GUILayout.Label(renderFpsCap.ToString(), sliderValueStyle, GUILayout.Width(50));
    GUILayout.EndHorizontal();

    if (renderFpsCap != previousRenderFpsCap)
    {
      ApplyRenderCap();
    }

    for (int i = 0; i < lines.Length; i++)
    {
      GUILayout.Label(lines[i], style);
    }
    GUILayout.EndArea();

    // Intercept mouse events AFTER drawing to prevent clicks from passing through to the game
    if (boxRect.Contains(Event.current.mousePosition))
    {
      if (Event.current.type == EventType.MouseDown || Event.current.type == EventType.MouseDrag || Event.current.type == EventType.MouseUp)
      {
        Event.current.Use();
      }
    }
  }

}
