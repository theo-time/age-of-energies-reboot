using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

/// <summary>
/// Per-agent logger that automatically prefixes messages with agent name
/// and writes to both Unity console and agent-specific log file.
/// </summary>
public class AgentLogger
{
  private readonly string agentName;
  private readonly string logFilePath;
  private static string runDirectory;
  private readonly bool enableConsoleLogging;
  private readonly bool enableFileLogging;
  private StreamWriter logWriter;

  // State tracking for change detection
  private float lastLoggedHunger = -1;
  private float lastLoggedEnergy = -1;
  private string lastLoggedNeedName = null;
  private string lastLoggedTaskName = null;
  private Vector2 lastLoggedPosition = Vector2.negativeInfinity;
  private int? lastLoggedExploringSinceTick = null;
  private bool lastLoggedIsInHome = false;
  private bool lastLoggedIsResting = false;
  private Dictionary<ResourceType, int> lastLoggedResources = new Dictionary<ResourceType, int>();

  /// <summary>
  /// Initialize the run directory for this play session.
  /// Called when the first agent logger is created.
  /// </summary>
  private static void EnsureRunDirectoryInitialized()
  {
    if (string.IsNullOrEmpty(runDirectory))
    {
      string timestamp = DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss");
      runDirectory = Path.Combine(Application.dataPath, "Logs", "Runs", timestamp);
    }
  }

  /// <summary>
  /// Reset the run directory for a new play session.
  /// Should be called when entering play mode.
  /// </summary>
  [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
  private static void ResetStatics()
  {
    runDirectory = null;
  }

  public AgentLogger(Agent agent, GameConfig config)
  {
    agentName = agent.gameObject.name;
    enableConsoleLogging = config?.debug.enableAgentConsoleLogs ?? true;
    enableFileLogging = config?.debug.enableAgentFileLogs ?? true;

    if (!enableFileLogging)
      return;

    EnsureRunDirectoryInitialized();

    if (enableFileLogging && !string.IsNullOrEmpty(runDirectory))
    {
      logFilePath = Path.Combine(runDirectory, $"{agentName}.txt");

      try
      {
        // Create log directory if it doesn't exist
        Directory.CreateDirectory(runDirectory);

        // Create StreamWriter with AutoFlush for immediate writes
        logWriter = new StreamWriter(logFilePath, false); // false = overwrite
        logWriter.AutoFlush = true;

        // Write header
        logWriter.WriteLine($"=== Log for {agentName} ===");
        logWriter.WriteLine($"Started at: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
        logWriter.WriteLine();
      }
      catch (Exception e)
      {
        Debug.LogError($"Failed to create log file for {agentName}: {e.Message}");
      }
    }
  }

  ~AgentLogger()
  {
    // Finalize and close the stream
    logWriter?.Close();
    logWriter?.Dispose();
  }

  public void LogInfo(string message)
  {
    Log(message, "INFO");
  }

  public void LogWarning(string message)
  {
    Log(message, "WARNING");
  }

  private void Log(string message, string level)
  {
    long tickTime = TimeManager.Instance.totalTicks;
    string formattedMessage = $"[{tickTime}] [{level}]: {message}";

    if (enableConsoleLogging)
    {
      switch (level)
      {
        case "INFO":
          Debug.Log(formattedMessage);
          break;
        case "WARNING":
          Debug.LogWarning(formattedMessage);
          break;
        case "ERROR":
          Debug.LogError(formattedMessage);
          break;
      }
    }
    if (enableFileLogging)
      WriteToFile(formattedMessage);

  }


  private void WriteToFile(string message)
  {
    if (logWriter == null) return;

    try
    {
      string timestampedMessage = $"[{DateTime.Now:HH:mm:ss.fff}] {message}";
      logWriter.WriteLine(timestampedMessage);
      // AutoFlush is enabled, so this writes immediately to disk
    }
    catch (Exception e)
    {
      // Silently fail to avoid log spam
      Debug.LogError($"Failed to write to log file: {e.Message}");
    }
  }

  /// <summary>
  /// Log agent state only if something has changed since last log.
  /// </summary>
  public void LogStateIfChanged(Agent agent, Need currentNeed, Task currentTask, int? exploringSinceTick, int explorationDirectionLockTicks)
  {
    if (!HasStateChanged(agent, currentNeed, currentTask, exploringSinceTick))
      return;

    LogState(agent, currentNeed, currentTask, exploringSinceTick, explorationDirectionLockTicks);
  }

  private bool HasStateChanged(Agent agent, Need currentNeed, Task currentTask, int? exploringSinceTick)
  {
    // Round values to match display precision
    float currentHunger = Mathf.Round(agent.hunger);
    float currentEnergy = Mathf.Round(agent.energy);
    string currentNeedName = currentNeed != null ? currentNeed.Name : "none";
    string currentTaskName = currentTask != null ? currentTask.name.ToString() : "none";
    Vector2 currentPos = new Vector2(Mathf.Round(agent.gridPosition.x), Mathf.Round(agent.gridPosition.y));

    // Check if any state variable has changed
    bool changed =
      currentHunger != lastLoggedHunger ||
      currentEnergy != lastLoggedEnergy ||
      currentNeedName != lastLoggedNeedName ||
      currentTaskName != lastLoggedTaskName ||
      currentPos != lastLoggedPosition ||
      exploringSinceTick != lastLoggedExploringSinceTick ||
      agent.isInHome != lastLoggedIsInHome ||
      agent.isResting != lastLoggedIsResting;

    // Check resources
    var currentResources = agent.resources.getResources();
    if (currentResources.Count != lastLoggedResources.Count)
    {
      changed = true;
    }
    else
    {
      foreach (var kvp in currentResources)
      {
        if (!lastLoggedResources.TryGetValue(kvp.Key, out int lastAmount) || lastAmount != kvp.Value)
        {
          changed = true;
          break;
        }
      }
    }

    return changed;
  }

  private void LogState(Agent agent, Need currentNeed, Task currentTask, int? exploringSinceTick, int explorationDirectionLockTicks)
  {
    string needName = currentNeed != null ? currentNeed.Name : "none";
    string taskName = currentTask != null ? currentTask.name.ToString() : "none";
    string explorationStatus = "idle";
    if (exploringSinceTick.HasValue)
    {
      int explorationDuration = agent.Brain.brainTick - exploringSinceTick.Value;
      bool isDirectionLocked = explorationDuration < explorationDirectionLockTicks;
      explorationStatus = isDirectionLocked
        ? $"LOCKED ({explorationDuration}/{explorationDirectionLockTicks}t)"
        : $"REFRESH ({explorationDuration}/{explorationDirectionLockTicks}t)";
    }

    // Format key stats with fixed width for easier scanning
    string hungerStatus = agent.hunger < 30 ? "✓" : agent.hunger > 80 ? "!" : " ";
    string energyStatus = agent.energy > 70 ? "✓" : agent.energy < 30 ? "!" : " ";
    string homeStatus = agent.isInHome ? "🏠" : "";
    string restingStatus = agent.isResting ? "💤" : "";

    string brainTick = $"Tick={agent.Brain.brainTick}";
    string stats = $"H:{agent.hunger:F0}{hungerStatus} E:{agent.energy:F0}{energyStatus}{homeStatus}{restingStatus}";
    string needTask = $"Need={needName,-8} Task={taskName}";
    string position = $"Pos=({agent.gridPosition.x:F0},{agent.gridPosition.y:F0})";
    string exploration = explorationStatus != "idle" ? $"Exploring:{explorationStatus}" : "";

    // Build compact log line
    string logLine = $"[STATE] {brainTick} | {stats} | {needTask} | {position}";
    if (exploration != "")
      logLine += $" | {exploration}";

    LogInfo(logLine);

    // Log resources if agent has any
    var resources = agent.resources.getResources();
    if (resources.Count > 0)
    {
      string resourcesStr = string.Join(", ", resources.Select(kvp => $"{kvp.Key}:{kvp.Value}"));
      LogInfo($"       └─ Inventory: {resourcesStr}");
    }

    // Store current state for next comparison
    lastLoggedHunger = Mathf.Round(agent.hunger);
    lastLoggedEnergy = Mathf.Round(agent.energy);
    lastLoggedNeedName = needName;
    lastLoggedTaskName = taskName;
    lastLoggedPosition = new Vector2(Mathf.Round(agent.gridPosition.x), Mathf.Round(agent.gridPosition.y));
    lastLoggedExploringSinceTick = exploringSinceTick;
    lastLoggedIsInHome = agent.isInHome;
    lastLoggedIsResting = agent.isResting;
    lastLoggedResources.Clear();
    foreach (var kvp in resources)
    {
      lastLoggedResources[kvp.Key] = kvp.Value;
    }
  }
}
