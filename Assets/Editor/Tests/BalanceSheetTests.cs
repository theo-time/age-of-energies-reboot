using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

/// <summary>
/// The rules of the balance sheet on the settings of the game: a change that breaks one of them fails here.
/// </summary>
public class BalanceSheetTests
{
  private static IEnumerable<TestCaseData> Rules()
  {
    foreach (BalanceSheet.Rule rule in new BalanceSheet(BalanceRunner.LoadConfig()).Rules)
      yield return new TestCaseData(rule).SetName(rule.Name);
  }

  [TestCaseSource(nameof(Rules))]
  public void SettingsAreCoherent(BalanceSheet.Rule rule) => Assert.IsTrue(rule.IsKept, rule.Detail);

  [Test]
  public void ASettingThatBreaksARuleIsNoticed()
  {
    GameConfig config = Object.Instantiate(BalanceRunner.LoadConfig());
    config.village.foodReserveDays = 0;
    Assert.IsFalse(new BalanceSheet(config).Rules.Find(rule => rule.Name == "The food reserve covers the winter").IsKept);
    Object.DestroyImmediate(config);
  }
}
