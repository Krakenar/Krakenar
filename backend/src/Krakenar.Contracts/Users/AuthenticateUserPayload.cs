namespace Krakenar.Contracts.Users;

public record AuthenticateUserPayload
{
  public string Username { get; set; } = string.Empty;
  public string Password { get; set; } = string.Empty;

  public AuthenticateUserPayload()
  {
  }

  public AuthenticateUserPayload(string username, string password)
  {
    Username = username;
    Password = password;
  }
}
