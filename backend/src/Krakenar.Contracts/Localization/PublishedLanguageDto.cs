namespace Krakenar.Contracts.Localization;

public class PublishedLanguageDto
{
  public Guid Id { get; set; }

  public bool IsDefault { get; set; }
  public LocaleDto Locale { get; set; } = new();

  public override bool Equals(object? obj) => obj is PublishedLanguageDto language && language.Id == Id;
  public override int GetHashCode() => Id.GetHashCode();
  public override string ToString() => $"{Locale.DisplayName} ({Locale.Code}) | {base.ToString()} (Id={Id})";
}
