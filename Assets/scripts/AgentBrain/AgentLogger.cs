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
  private static readonly bool loggingEnabled;

  static AgentLogger()
  {
    loggingEnabled = AgentDebug.AI_DEBUG_ENABLED;
    if (loggingEnabled)
    {
      // Create run directory with timestamp
      string timestamp = DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss");
      runDirectory = Path.Combine(Application.dataPath, "Logs", "Runs", timestamp);

      try
      {
        Directory.CreateDirectory(runDirectory);
      }
      catch (Exception e)
      {
        Debug.LogError($"Failed to create log directory: {e.Message}");
      }
    }
  }

  public AgentLogger(Agent agent)
  {
    agentName = agent.gameObject.name;

    if (loggingEnabled && !string.IsNullOrEmpty(runDirectory))
    {
      logFilePath = Path.Combine(runDirectory, $"{agentName}.txt");

      try
      {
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

  public void Log(string message)
  {
    if (!loggingEnabled) return;

    string formattedMessage = $"<{agentName}>: {message}";
    Debug.Log(formattedMessage);

    WriteToFile(formattedMessage);
  }

  public void LogWarning(string message)
  {
    if (!loggingEnabled) return;

    string formattedMessage = $"<{agentName}>: {message}";
    Debug.LogWarning(formattedMessage);

    WriteToFile($"[WARNING] {formattedMessage}");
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
