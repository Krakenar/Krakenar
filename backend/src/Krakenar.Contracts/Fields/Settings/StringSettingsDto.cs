namespace Krakenar.Contracts.Fields.Settings;

public interface IStringSettings
{
  int? MinimumLength { get; }
  int? MaximumLength { get; }
  string? Pattern { get; }
}

public record StringSettingsDto : IStringSettings
{
  public int? MinimumLength { get; set; }
  public int? MaximumLength { get; set; }
  public string? Pattern { get; set; }

  public StringSettingsDto()
  {
  }

  public StringSettingsDto(IStringSettings @string) : this(@string.MinimumLength, @string.MaximumLength, @string.Pattern)
  {
  }

  public StringSettingsDto(int? minimumLength, int? maximumLength, string? pattern)
  {
    MinimumLength = minimumLength;
    MaximumLength = maximumLength;
    Pattern = pattern;
  }
}
