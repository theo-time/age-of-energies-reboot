using UnityEngine;
using System;

public class TimeManager : MonoBehaviour
{

  public static TimeManager Instance { get; private set; }

  [Header("Simulation")]
  [Min(1)] public int targetTicksPerSecond = 60;
  [Min(1)] public int maxTargetTicksPerSecond = 1000;
  [Min(1)] public int maxTicksProcessedPerFrame = 8;
  [Range(0.1f, 1f)] public float simulationBudgetRatio = 0.8f;
  [Min(0.25f)] public float minSimulationBudgetMs = 1f;

  [Header("Rendering")]
  [Min(1)] public int renderFpsCap = 60;
  [Min(1)] public int maxRenderFpsCap = 240;

  [Header("In-Game Calendar")]
  [Min(1)] public int ticksPerDay = 300;

  [Header("Safety")]
  [Min(0.01f)] public float maxFrameDeltaSeconds = 0.25f;
  [Min(0.1f)] public float maxBacklogSeconds = 1f;

  public long totalTicks { get; private set; }
  public long droppedTicks { get; private set; }
  public long budgetLimitedFrames { get; private set; }
  public int currentDay { get; private set; }
  public float dayProgress01 { get; private set; }
  public float currentTicksPerSecond { get; private set; }
  public float currentFramesPerSecond { get; private set; }
  public float simulationBacklogSeconds => tickAccumulator;

  public event Action OnSimulationTick;

  private static Rect debugUIRect;
  public static bool IsMouseOverUI
  {
    get
    {
      // Convert Input.mousePosition (bottom-left origin) to GUI coordinates (top-left origin)
      Vector2 mousePos = Input.mousePosition;
      mousePos.y = Screen.height - mousePos.y;
      return debugUIRect.Contains(mousePos);
    }
  }

  private float tickAccumulator;
  private float fpsSampleTimer;
  private float tpsSampleTimer;
  private int fpsSampleFrames;
  private int tpsSampleTicks;

  void Awake()
  {
    if (Instance != null) Destroy(gameObject);
    else Instance = this;

    ApplyRenderCap();
  }

  void OnValidate()
  {
    targetTicksPerSecond = Mathf.Clamp(targetTicksPerSecond, 1, Mathf.Max(1, maxTargetTicksPerSecond));
    maxTargetTicksPerSecond = Mathf.Max(1, maxTargetTicksPerSecond);
    maxTicksProcessedPerFrame = Mathf.Max(1, maxTicksProcessedPerFrame);
    simulationBudgetRatio = Mathf.Clamp(simulationBudgetRatio, 0.1f, 1f);
    minSimulationBudgetMs = Mathf.Max(0.25f, minSimulationBudgetMs);
    renderFpsCap = Mathf.Max(1, renderFpsCap);
    maxRenderFpsCap = Mathf.Max(1, maxRenderFpsCap);
    renderFpsCap = Mathf.Clamp(renderFpsCap, 1, maxRenderFpsCap);
    ticksPerDay = Mathf.Max(1, ticksPerDay);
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
    float delta = Mathf.Min(Time.unscaledDeltaTime, maxFrameDeltaSeconds);

    fpsSampleFrames++;
    fpsSampleTimer += delta;
    tpsSampleTimer += delta;

    int clampedTargetTicksPerSecond = Mathf.Clamp(targetTicksPerSecond, 1, maxTargetTicksPerSecond);
    float tickIntervalSeconds = 1f / clampedTargetTicksPerSecond;
    tickAccumulator += delta;

    float targetFrameDurationSeconds = 1f / Mathf.Max(1, renderFpsCap);
    float simulationBudgetSeconds = Mathf.Max(minSimulationBudgetMs / 1000f, targetFrameDurationSeconds * simulationBudgetRatio);
    double updateStartTime = Time.realtimeSinceStartupAsDouble;

    int ticksProcessedThisFrame = 0;
    while (tickAccumulator >= tickIntervalSeconds && ticksProcessedThisFrame < maxTicksProcessedPerFrame)
    {
      double elapsed = Time.realtimeSinceStartupAsDouble - updateStartTime;
      if (elapsed >= simulationBudgetSeconds)
      {
        budgetLimitedFrames++;
        break;
      }

      RunSimulationTick();
      tickAccumulator -= tickIntervalSeconds;
      ticksProcessedThisFrame++;
    }

    if (tickAccumulator > maxBacklogSeconds)
    {
      long dropped = (long)((tickAccumulator - maxBacklogSeconds) / tickIntervalSeconds);
      droppedTicks += dropped;
      tickAccumulator = maxBacklogSeconds;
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

  void RunSimulationTick()
  {
    totalTicks++;
    tpsSampleTicks++;

    currentDay = (int)(totalTicks / ticksPerDay);
    dayProgress01 = (totalTicks % ticksPerDay) / (float)ticksPerDay;

    if (Population.Instance != null)
    {
      var agents = Population.Instance.GetAgents();
      for (int i = agents.Count - 1; i >= 0; i--)
      {
        Agent agent = agents[i];
        if (agent != null)
        {
          agent.SimTick();
        }
      }
    }

    OnSimulationTick?.Invoke();

  }

  void OnGUI()
  {
    GUIStyle style = new GUIStyle(GUI.skin.label);
    style.fontSize = 16;
    style.normal.textColor = Color.white;

    GUIStyle sectionStyle = new GUIStyle(style);
    sectionStyle.fontStyle = FontStyle.Bold;

    GUIStyle sliderValueStyle = new GUIStyle(style);
    sliderValueStyle.alignment = TextAnchor.MiddleRight;

    string[] lines =
    {
      $"Target TPS: {targetTicksPerSecond}",
      $"Actual TPS: {currentTicksPerSecond:F1}",
      $"Render FPS cap: {renderFpsCap}",
      $"Actual FPS: {currentFramesPerSecond:F1}",
      $"Total Ticks: {totalTicks}",
      $"Day: {currentDay} ({dayProgress01 * 100f:F1}%)",
      $"Tick Backlog: {simulationBacklogSeconds * 1000f:F1} ms",
      $"Dropped Ticks: {droppedTicks}",
      $"Budget-Limited Frames: {budgetLimitedFrames}",
      $"Population: {(Population.Instance == null ? 0 : Population.Instance.populationSize)}",
      $"Dead Agents: {(Population.Instance == null ? 0 : Population.Instance.deadAgents)}"
    };

    float boxWidth = 280f;
    float boxHeight = 600f;
    Rect boxRect = new Rect(10, 10, boxWidth, boxHeight);
    debugUIRect = boxRect; // Store rect for IsMouseOverUI check

    // Draw slightly transparent dark background
    GUI.color = new Color(0f, 0f, 0f, 0.85f);
    GUI.DrawTexture(boxRect, Texture2D.whiteTexture);
    GUI.color = Color.white;

    GUILayout.BeginArea(boxRect);
    GUILayout.Label("Runtime Controls", sectionStyle);

    GUILayout.Label("Target TPS", style);
    GUILayout.BeginHorizontal();
    int previousTargetTicksPerSecond = targetTicksPerSecond;
    int sliderTargetTicksPerSecond = Mathf.RoundToInt(GUILayout.HorizontalSlider(targetTicksPerSecond, 1, maxTargetTicksPerSecond, GUILayout.Width(120)));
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
