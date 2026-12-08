namespace Krakenar.Contracts.Sessions;

public record SignInSessionPayload
{
  public string Username { get; set; } = string.Empty;
  public string Password { get; set; } = string.Empty;

  public bool IsPersistent { get; set; }

  public List<CustomAttributeDto> CustomAttributes { get; set; } = [];

  public SignInSessionPayload()
  {
  }

  public SignInSessionPayload(string username, string password, bool isPersistent = false, IEnumerable<CustomAttributeDto>? customAttributes = null)
  {
    Username = username;
    Password = password;

    IsPersistent = isPersistent;

    if (customAttributes is not null)
    {
      CustomAttributes.AddRange(customAttributes);
    }
  }
}
