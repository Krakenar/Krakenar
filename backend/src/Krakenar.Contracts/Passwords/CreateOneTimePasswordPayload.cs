namespace Krakenar.Contracts.Passwords;

public record CreateOneTimePasswordPayload
{
  public Guid? Id { get; set; }

  public string? User { get; set; }

  public string Characters { get; set; } = string.Empty; // TODO(fpion): nullable
  public int Length { get; set; }

  public DateTime? ExpiresOn { get; set; }
  public int? MaximumAttempts { get; set; }

  public List<CustomAttributeDto> CustomAttributes { get; set; } = [];

  public CreateOneTimePasswordPayload()
  {
  }

  public CreateOneTimePasswordPayload(string characters, int length)
  {
    Characters = characters;
    Length = length;
  }
}
