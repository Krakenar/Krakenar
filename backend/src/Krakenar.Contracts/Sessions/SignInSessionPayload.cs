namespace Krakenar.Contracts.Sessions;

public record SignInSessionPayload
{
  public string Username { get; set; } = string.Empty;
  public string Password { get; set; } = string.Empty;

  public bool IsPersistent { get; set; }

  public Dictionary<string, string> CustomAttributes { get; set; } = [];

  public SignInSessionPayload()
  {
  }

  public SignInSessionPayload(string username, string password, bool isPersistent = false, IEnumerable<KeyValuePair<string, string>>? customAttributes = null)
  {
    Username = username;
    Password = password;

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
