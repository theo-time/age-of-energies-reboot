using UnityEngine;

/// <summary>
/// How attached a villager is to the village, 0 to 100. Moves once a day with the life the village gives them.
/// Below one threshold they stop obeying, below a lower one they leave.
/// </summary>
public class Loyalty
{
  public const float Max = 100f;

  private readonly GameConfig.LoyaltyConfig config;

  public float Value { get; private set; }

  /// <summary>A villager who no longer obeys gathers on closed land and pays no tax.</summary>
  public bool Obeys => Value >= config.disobeyBelow;
  public bool WantsToLeave => Value < config.leaveBelow;

  public Loyalty(GameConfig.LoyaltyConfig config)
  {
    this.config = config;
    Value = config.starting;
  }

  /// <summary>Something good from the ruler, outside of daily life.</summary>
  public void Gain(float amount)
  {
    Value = Mathf.Clamp(Value + amount, 0f, Max);
  }

  public void EndDay(float hunger, bool isWarm, bool isHoused, float taxRate)
  {
    float change = 0f;

    bool isHungry = hunger > config.hungryAbove;
    if (isHungry)
      change -= config.hungryLoss;
    else if (isWarm && isHoused)
      change += config.goodDayGain;

    float taxPointsTooMany = Mathf.Max(0f, (taxRate - config.acceptedTaxRate) * 100f);
    change -= taxPointsTooMany * config.lossPerTaxPoint;

    Value = Mathf.Clamp(Value + change, 0f, Max);
  }
}
