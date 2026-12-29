using NUnit.Framework;

public class SnowCoverTests
{
  [TestCase(Season.Spring, 1, 0f, 0f)] // No snow on the first day of the game
  [TestCase(Season.Autumn, 1, 14.9f, 0f)]
  [TestCase(Season.Winter, 1, 1f, 0.5f)]
  [TestCase(Season.Winter, 1, 10f, 1f)]
  [TestCase(Season.Spring, 2, 0f, 1f)]
  [TestCase(Season.Spring, 2, 1.5f, 0.25f)]
  [TestCase(Season.Summer, 2, 0f, 0f)]
  public void SnowFallsInWinterAndMeltsInSpring(Season season, int year, float days, float expected)
  {
    Assert.AreEqual(expected, SnowCover.GetCover(season, year, days, 2f), 0.0001f);
  }

  [TestCase(Season.Spring, 1f, 0f)]
  [TestCase(Season.Summer, 5f, 0f)]
  [TestCase(Season.Autumn, 0f, 0f)]
  [TestCase(Season.Autumn, 1.5f, 0.5f)]
  [TestCase(Season.Autumn, 5f, 1f)]
  [TestCase(Season.Winter, 0f, 1f)] // Until the snow covers them
  public void LeavesTurnInAutumn(Season season, float days, float expected)
  {
    Assert.AreEqual(expected, SnowCover.GetAutumnLeaves(season, days, 3f), 0.0001f);
  }
}
