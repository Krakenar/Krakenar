namespace Krakenar.Contracts.Realms;

public record CreateOrReplaceRealmPayload
{
  public string UniqueSlug { get; set; } = string.Empty;
  public string? DisplayName { get; set; }
  public string? Description { get; set; }
  public string? Url { get; set; }

  // TODO(fpion): Secret

  // TODO(fpion): UniqueNameSettings
  // TODO(fpion): PasswordSettings
  public bool RequireUniqueEmail { get; set; }
  public bool RequireConfirmedAccount { get; set; }

  public List<CustomAttributeDto> CustomAttributes { get; set; } = [];

  public CreateOrReplaceRealmPayload()
  {
  }

  public CreateOrReplaceRealmPayload(string uniqueSlug)
  {
    UniqueSlug = uniqueSlug;
  }
}
