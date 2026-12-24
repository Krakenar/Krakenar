namespace Krakenar.Contracts.Passwords;

public record CreateOneTimePasswordPayload
{
  public Guid? Id { get; set; }

  public string? User { get; set; }

  public string? Characters { get; set; }
  public int? Length { get; set; }

  public DateTime? ExpiresOn { get; set; }
  public int? MaximumAttempts { get; set; }

  public Dictionary<string, string> CustomAttributes { get; set; } = [];
}
