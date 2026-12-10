namespace Krakenar.Contracts.Passwords;

public record ValidateOneTimePasswordPayload
{
  public string Password { get; set; } = string.Empty;

  public List<CustomAttributeDto> CustomAttributes { get; set; } = [];

  public ValidateOneTimePasswordPayload()
  {
  }

  public ValidateOneTimePasswordPayload(string password)
  {
    Password = password;
  }
}
