public abstract class Strategy
{
  public abstract Task GetRootTask(Agent agent);
}

public class SedentaryStrategy : Strategy
{
  public override Task GetRootTask(Agent agent)
  {
    return new BuildHouseTask(agent);
  }
}