namespace Krakenar.Contracts.Localization;

public record LocaleDto
{
  public int Id { get; set; }
  public string Code { get; set; } = string.Empty;
  public string DisplayName { get; set; } = string.Empty;
  public string EnglishName { get; set; } = string.Empty;
  public string NativeName { get; set; } = string.Empty;

  public LocaleDto()
  {
  }

  public LocaleDto(string code) : this(CultureInfo.GetCultureInfo(code))
  {
  }

  public LocaleDto(CultureInfo culture)
  {
    Id = culture.LCID;
    Code = culture.Name;
    DisplayName = culture.DisplayName;
    EnglishName = culture.EnglishName;
    NativeName = culture.NativeName;
  }
}
