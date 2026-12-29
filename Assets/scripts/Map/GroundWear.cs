using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>How much each tile is walked on. Steps add up, and a part of them is forgotten every day.</summary>
public class GroundWear
{
  private readonly float[,] steps;
  private readonly bool[,] isPath;
  private readonly List<Vector2Int> walkedOn = new List<Vector2Int>();
  private readonly float stepsToPath;
  private readonly float stepsToGrass;
  private readonly float keptPerDay;

  /// <summary>A tile became a path (true) or grass again (false).</summary>
  public event Action<Vector2Int, bool> Changed;

  /// <param name="stepsToPath">Grass gives way from this many steps on</param>
  /// <param name="stepsToGrass">It grows back below this. Lower than stepsToPath, so that a tile does not change back and forth.</param>
  /// <param name="keptPerDay">Share of the steps that still shows a day later</param>
  public GroundWear(int width, int height, float stepsToPath, float stepsToGrass, float keptPerDay)
  {
    steps = new float[width, height];
    isPath = new bool[width, height];
    this.stepsToPath = stepsToPath;
    this.stepsToGrass = stepsToGrass;
    this.keptPerDay = keptPerDay;
  }

  public void AddStep(Vector2Int position)
  {
    if (steps[position.x, position.y] == 0f)
      walkedOn.Add(position);
    steps[position.x, position.y]++;
    if (!isPath[position.x, position.y] && steps[position.x, position.y] >= stepsToPath)
      Set(position, true);
  }

  public void EndDay()
  {
    for (int i = walkedOn.Count - 1; i >= 0; i--)
    {
      Vector2Int position = walkedOn[i];
      float left = steps[position.x, position.y] * keptPerDay;
      if (isPath[position.x, position.y] && left < stepsToGrass)
        Set(position, false);
      if (left < 0.5f && !isPath[position.x, position.y])
      {
        left = 0f;
        walkedOn[i] = walkedOn[walkedOn.Count - 1];
        walkedOn.RemoveAt(walkedOn.Count - 1);
      }
      steps[position.x, position.y] = left;
    }
  }

  private void Set(Vector2Int position, bool path)
  {
    isPath[position.x, position.y] = path;
    Changed?.Invoke(position, path);
  }
}
