namespace Krakenar.Contracts.Users;

public record AuthenticateUserPayload
{
  public string User { get; set; } = string.Empty;
  public string Password { get; set; } = string.Empty;

  public AuthenticateUserPayload()
  {
  }

  public AuthenticateUserPayload(string user, string password)
  {
    User = user;
    Password = password;
  }
}
