using NUnit.Framework;

public class DragGestureTests
{
  [Test]
  public void AClickUsedByAMapToolNeverBecomesADrag()
  {
    // Placing a building: the tool is active on the press, then goes away while the button is still down
    var drag = new DragGesture();
    Assert.IsFalse(drag.Update(pressed: true, held: true, isBlocked: true));
    drag.Update(pressed: false, held: true, isBlocked: false);
    Assert.IsFalse(drag.IsDragging);
  }

  [Test]
  public void ADragStartsOnTheFreeMapAndGoesOnOverTheInterface()
  {
    var drag = new DragGesture();
    Assert.IsTrue(drag.Update(true, true, false));
    Assert.IsFalse(drag.Update(false, true, true));
    Assert.IsTrue(drag.IsDragging);
    drag.Update(false, false, false);
    Assert.IsFalse(drag.IsDragging);
    drag.Update(false, true, false);
    Assert.IsFalse(drag.IsDragging);
  }
}
