using NUnit.Framework;

public class GameReportTests
{
  [TestCase(20, 0, GameOutcome.Playing)]
  [TestCase(1, 9, GameOutcome.Playing)]
  [TestCase(1, 10, GameOutcome.Won)]
  [TestCase(0, 3, GameOutcome.Lost)]
  [TestCase(0, 10, GameOutcome.Lost)]
  public void TheEndIsJudgedOnPeopleAndYears(int population, int yearsCompleted, GameOutcome expected)
  {
    Assert.AreEqual(expected, GameReport.Judge(population, yearsCompleted, 10));
  }
}
