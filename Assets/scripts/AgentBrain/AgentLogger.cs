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
  private static readonly string runDirectory;
  private readonly bool enableConsoleLogging;
  private readonly bool enableFileLogging;

  static AgentLogger()
  {
    // Create run directory with timestamp (even if not initially enabled, for consistency)
    string timestamp = DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss");
    runDirectory = Path.Combine(Application.dataPath, "Logs", "Runs", timestamp);
  }

  public AgentLogger(Agent agent, GameConfig config)
  {
    agentName = agent.gameObject.name;
    enableConsoleLogging = config?.debug.enableAgentConsoleLogs ?? true;
    enableFileLogging = config?.debug.enableAgentFileLogs ?? true;

    if (!enableFileLogging)
      return;

    if (enableFileLogging && !string.IsNullOrEmpty(runDirectory))
    {
      logFilePath = Path.Combine(runDirectory, $"{agentName}.txt");

      try
      {
        // Create log directory if it doesn't exist
        Directory.CreateDirectory(runDirectory);

        // Create initial log file with header
        File.WriteAllText(logFilePath, $"=== Log for {agentName} ===\n");
        File.AppendAllText(logFilePath, $"Started at: {DateTime.Now:yyyy-MM-dd HH:mm:ss}\n\n");
      }
      catch (Exception e)
      {
        Debug.LogError($"Failed to create log file for {agentName}: {e.Message}");
      }
    }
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
    if (string.IsNullOrEmpty(logFilePath)) return;

    try
    {
      string timestampedMessage = $"[{DateTime.Now:HH:mm:ss.fff}] {message}\n";
      File.AppendAllText(logFilePath, timestampedMessage);
    }
    catch (Exception e)
    {
      // Silently fail to avoid log spam
      Debug.LogError($"Failed to write to log file: {e.Message}");
    }
  }
}
