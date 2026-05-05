using UnityEngine;

/// <summary>
/// Centralized debug configuration for agent brain logging.
/// Toggle AI_DEBUG_ENABLED to activate/deactivate all agent AI logs.
/// </summary>
public static class AgentDebug
{
  public const bool AI_DEBUG_ENABLED = false;

  public static void Log(string message)
  {
    if (AI_DEBUG_ENABLED)
    {
      Debug.Log(message);
    }
  }

  public static void LogWarning(string message)
  {
    if (AI_DEBUG_ENABLED)
    {
      Debug.LogWarning(message);
    }
  }
}
