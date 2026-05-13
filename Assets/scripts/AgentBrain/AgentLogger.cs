using System;
using System.IO;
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
    string formattedMessage = $"[{tickTime}] [{agentName}] [{level}]: {message}";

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
}
