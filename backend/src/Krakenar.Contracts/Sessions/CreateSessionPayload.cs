namespace Krakenar.Contracts.Sessions;

public record CreateSessionPayload
{
  public string User { get; set; } = string.Empty;

  public bool IsPersistent { get; set; }

  public Dictionary<string, string> CustomAttributes { get; set; } = [];

  public CreateSessionPayload()
  {
  }

  public CreateSessionPayload(string user, bool isPersistent = false, IEnumerable<KeyValuePair<string, string>>? customAttributes = null)
  {
    User = user;

    IsPersistent = isPersistent;

    if (customAttributes is not null)
    {
      foreach (KeyValuePair<string, string> customAttribute in customAttributes)
      {
        CustomAttributes[customAttribute.Key] = customAttribute.Value;
      }
    }
  }
}
