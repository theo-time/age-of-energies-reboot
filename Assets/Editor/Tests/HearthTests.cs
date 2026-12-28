using NUnit.Framework;

public class HearthTests
{
  [Test]
  public void BurnsWholePiecesAndStaysLit()
  {
    var hearth = new Hearth();
    int pile = 10;
    for (int i = 0; i < 10; i++)
      hearth.Burn(0.5f, amount => { pile -= amount; return amount; });

    Assert.AreEqual(5, pile);
    Assert.IsTrue(hearth.IsLit);
  }

  [Test]
  public void GoesOutWithoutWoodAndRestartsWithoutDebt()
  {
    var hearth = new Hearth();
    hearth.Burn(1f, _ => 0);
    hearth.Burn(1f, _ => 0);
    Assert.IsFalse(hearth.IsLit);

    int asked = 0;
    hearth.Burn(1f, amount => { asked = amount; return amount; });
    Assert.AreEqual(1, asked);
    Assert.IsTrue(hearth.IsLit);
  }
}
