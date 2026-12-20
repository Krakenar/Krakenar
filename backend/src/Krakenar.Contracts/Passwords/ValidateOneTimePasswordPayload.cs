namespace Krakenar.Contracts.Passwords;

public record ValidateOneTimePasswordPayload
{
  public string Password { get; set; } = string.Empty;

  public Dictionary<string, string> CustomAttributes { get; set; } = [];

  public ValidateOneTimePasswordPayload()
  {
  }

  public ValidateOneTimePasswordPayload(string password)
  {
    Password = password;
  }
}
