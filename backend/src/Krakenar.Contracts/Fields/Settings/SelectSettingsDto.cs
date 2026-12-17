namespace Krakenar.Contracts.Fields.Settings;

public record SelectSettingsDto
{
  public List<SelectOptionDto> Options { get; set; } = [];
  public bool IsMultiple { get; set; }

  public SelectSettingsDto()
  {
  }

  public SelectSettingsDto(IEnumerable<SelectOptionDto> options, bool isMultiple = false)
  {
    Options.AddRange(options);
    IsMultiple = isMultiple;
  }
}
