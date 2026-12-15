namespace Krakenar.Contracts.Messages;

public record MessageTemplateDto
{
  public Guid? Id { get; set; }

  public string UniqueName { get; set; } = string.Empty;
  public string? DisplayName { get; set; }
}
