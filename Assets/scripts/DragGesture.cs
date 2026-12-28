/// <summary>
/// Follows a mouse button to tell when it is really dragging the map. A drag only starts with a press on the free map:
/// a button that was pressed for something else (the interface, a map tool) never turns into one while it is held.
/// </summary>
public class DragGesture
{
  public bool IsDragging { get; private set; }

  /// <param name="pressed">The button went down this frame</param>
  /// <param name="held">The button is down</param>
  /// <param name="isBlocked">Something else uses the mouse. Only matters for the press: a running drag goes on.</param>
  /// <returns>True on the frame the drag starts, when the anchor must be taken</returns>
  public bool Update(bool pressed, bool held, bool isBlocked)
  {
    bool starts = pressed && !isBlocked;
    IsDragging = held && (starts || (IsDragging && !pressed));
    return IsDragging && starts;
  }
}
