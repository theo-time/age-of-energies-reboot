using System;
using System.Collections.Generic;

/// <summary>
/// Tells the camera and the map tools whether the mouse is over a piece of interface.
/// Each interface registers its own test.
/// </summary>
public static class PointerOverUI
{
  private static readonly List<Func<bool>> tests = new List<Func<bool>>();

  public static void Register(Func<bool> isPointerOver) => tests.Add(isPointerOver);
  public static void Unregister(Func<bool> isPointerOver) => tests.Remove(isPointerOver);

  public static bool Check()
  {
    foreach (Func<bool> isPointerOver in tests)
    {
      if (isPointerOver())
        return true;
    }
    return false;
  }
}
