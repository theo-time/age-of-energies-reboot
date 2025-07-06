using System.Collections.Generic;

public class TaskContext
{
  private Dictionary<string, object> data = new Dictionary<string, object>();

  public void Set<T>(string key, T value)
  {
    data[key] = value;
  }

  public T Get<T>(string key)
  {
    if (data.TryGetValue(key, out object value) && value is T typed)
      return typed;

    throw new System.Exception($"Key {key} not found or of wrong type in TaskContext.");
  }

  public bool Has(string key)
  {
    return data.ContainsKey(key);
  }
}
