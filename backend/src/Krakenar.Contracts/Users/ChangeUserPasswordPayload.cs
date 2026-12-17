namespace Krakenar.Contracts.Users;

public record ChangeUserPasswordPayload
{
  public string Current { get; set; } = string.Empty;
  public string Password { get; set; } = string.Empty;

  public ChangeUserPasswordPayload()
  {
  }

  public ChangeUserPasswordPayload(string current, string password)
  {
    Current = current;
    Password = password;
  }
}
