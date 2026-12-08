using FluentValidation;
using FluentValidation.Validators;
using System.Collections.Frozen;

namespace Krakenar.Core.Validation;

public sealed class UrlValidator<T> : IPropertyValidator<T, string>
{
  private readonly FrozenSet<string> _schemes;

  public string Name { get; } = "UrlValidator";
  public IReadOnlyCollection<string> Schemes => [.. _schemes];

  public UrlValidator(IEnumerable<string>? schemes = null)
  {
    _schemes = (schemes ?? ["http", "https"]).Select(scheme => scheme.ToLowerInvariant()).ToFrozenSet(StringComparer.OrdinalIgnoreCase);
  }

  public string GetDefaultMessageTemplate(string errorCode)
  {
    return $"'{{PropertyName}}' must be a valid absolute Uniform Resource Locator (URL) using one of the following schemes: {string.Join(", ", _schemes)}.";
  }

  public bool IsValid(ValidationContext<T> context, string value)
  {
    try
    {
      Uri uri = new(value, UriKind.Absolute);
      return _schemes.Contains(uri.Scheme);
    }
    catch (Exception)
    {
      return false;
    }
  }
}
