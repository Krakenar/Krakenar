namespace Krakenar.Contracts.Sessions;

public record CreateSessionPayload
{
  public string User { get; set; } = string.Empty;

  public bool IsPersistent { get; set; }

  public List<CustomAttributeDto> CustomAttributes { get; set; } = [];

  public CreateSessionPayload()
  {
  }

  public CreateSessionPayload(string user, bool isPersistent = false, IEnumerable<CustomAttributeDto>? customAttributes = null)
  {
    User = user;

    IsPersistent = isPersistent;

    if (customAttributes is not null)
    {
      CustomAttributes.AddRange(customAttributes);
    }
  }
}
