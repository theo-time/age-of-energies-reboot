using UnityEngine;

/// <summary>
/// Action for an agent to rest and restore energy.
/// Energy restoration rate depends on whether the agent is inside a home or not.
/// Manages the isResting flag centrally.
/// </summary>
public static class RestAction
{
  /// <summary>
  /// Agent begins resting. Sets the resting flag.
  /// </summary>
  public static void StartResting(Agent agent)
  {
    if (!agent.isResting)
    {
      agent.isResting = true;
      agent.stopMoving();
    }
  }

  /// <summary>
  /// Agent rests and restores energy.
  /// </summary>
  /// <param name="ticks">How long this moment of rest lasted</param>
  /// <returns>Amount of energy restored</returns>
  public static float Execute(Agent agent, int ticks, GameConfig config)
  {
    // Ensure resting flag is set
    if (!agent.isResting)
    {
      agent.isResting = true;
    }

    float restoreRate = agent.isInHome
      ? agent.Rates.EnergyGainPerTickAtHome
      : agent.Rates.EnergyGainPerTickOutside;

    float oldEnergy = agent.energy;
    agent.energy += restoreRate * ticks;
    if (agent.energy >= config.agent.maxEnergy)
    {
      agent.energy = config.agent.maxEnergy;
      agent.OnRested();
    }
    float energyRestored = agent.energy - oldEnergy;

    return energyRestored;
  }

  /// <summary>
  /// Agent stops resting. Clears the resting flag.
  /// </summary>
  public static void StopResting(Agent agent)
  {
    if (agent.isResting)
    {
      agent.isResting = false;
    }
    agent.logger?.LogInfo($"Stopped resting. Current energy: {agent.energy:F2}");
  }

  /// <summary>
  /// Check if agent needs to rest (energy below threshold).
  /// </summary>
  public static bool NeedsRest(Agent agent, GameConfig config)
  {
    return agent.energy < config.agent.energyThreshold;
  }

  /// <summary>
  /// Check if agent's energy is fully restored.
  /// </summary>
  public static bool IsFullyRested(Agent agent, GameConfig config)
  {
    return agent.energy >= config.agent.maxEnergy;
  }
}
