namespace Krakenar.Contracts.Sessions;

public record RenewSessionPayload
{
  public string RefreshToken { get; set; } = string.Empty;

  public Dictionary<string, string> CustomAttributes { get; set; } = [];

  public RenewSessionPayload()
  {
  }

  public RenewSessionPayload(string refreshToken, IEnumerable<KeyValuePair<string, string>>? customAttributes = null)
  {
    RefreshToken = refreshToken;

    if (customAttributes is not null)
    {
      foreach (KeyValuePair<string, string> customAttribute in customAttributes)
      {
        CustomAttributes[customAttribute.Key] = customAttribute.Value;
      }
    }
  }
}
