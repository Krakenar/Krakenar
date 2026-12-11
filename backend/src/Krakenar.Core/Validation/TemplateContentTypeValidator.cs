using FluentValidation;
using FluentValidation.Validators;
using MediaTypeNames = System.Net.Mime.MediaTypeNames;

namespace Krakenar.Core.Validation;

public sealed class TemplateContentTypeValidator<T> : IPropertyValidator<T, string>
{
  public string Name { get; } = "TemplateContentTypeValidator";

  private readonly FrozenSet<string> _types;
  public IReadOnlyCollection<string> Types => [.. _types];

  public TemplateContentTypeValidator(IEnumerable<string>? types = null)
  {
    _types = (types ?? [MediaTypeNames.Text.Html, MediaTypeNames.Text.Plain]).Select(type => type.ToLowerInvariant()).ToFrozenSet(StringComparer.OrdinalIgnoreCase);
  }

  public string GetDefaultMessageTemplate(string errorCode)
  {
    return $"'{{PropertyName}}' must be one of the following: {string.Join(", ", _types)}.";
  }

  public bool IsValid(ValidationContext<T> context, string value)
  {
    return _types.Contains(value);
  }
}
