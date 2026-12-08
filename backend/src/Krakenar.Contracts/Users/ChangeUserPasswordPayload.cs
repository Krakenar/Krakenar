namespace Krakenar.Contracts.Users;

public record ChangeUserPasswordPayload
{
  public string? Current { get; set; }
  public string Password { get; set; } = string.Empty;

  public ChangeUserPasswordPayload()
  {
  }

  public ChangeUserPasswordPayload(string password, string? current = null)
  {
    Current = current;
    Password = password;
  }
}
