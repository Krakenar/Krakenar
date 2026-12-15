using FluentValidation;
using Krakenar.Core.Validation;

namespace Krakenar.Core.Localization;

public sealed class Locale
{
  public const int MaximumLength = 16;

  public string Code { get; }
  public string CodeNormalized => Normalize(Code);
  public CultureInfo Culture { get; }

  public Locale? Parent => LocalizationHelper.IsValidLocale(Culture.Parent) ? new(Culture.Parent) : null;

  public Locale(string code)
  {
    Code = code.Trim();
    new Validator().ValidateAndThrow(this);

    Culture = new CultureInfo(Code);
  }

  public Locale(CultureInfo culture)
  {
    Code = culture.Name;
    Culture = culture;
    new Validator().ValidateAndThrow(this);
  }

  public static string Normalize(string code) => code.Trim().ToUpperInvariant();
  public static Locale? TryCreate(string? value) => string.IsNullOrWhiteSpace(value) ? null : new(value);

  public override bool Equals(object? obj) => obj is Locale locale && locale.Code == Code;
  public override int GetHashCode() => Code.GetHashCode();
  public override string ToString() => $"{Culture.DisplayName} ({Code})";

  private sealed class Validator : AbstractValidator<Locale>
  {
    public Validator()
    {
      RuleFor(x => x.Code).Locale();
    }
  }
}
