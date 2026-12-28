using FluentValidation;
using FluentValidation.Validators;

namespace Krakenar.Core.Validation;

public sealed class TokenAlgorithmValidator<T> : IPropertyValidator<T, string>
{
  public string Name { get; } = "TokenAlgorithmValidator";

  private readonly FrozenSet<string> _algorithms;
  public IReadOnlyCollection<string> Algorithms => _algorithms.AsReadOnly();

  public TokenAlgorithmValidator(IEnumerable<string>? types = null)
  {
    _algorithms = (types ?? ["HS256", "HS384", "HS512"]).Select(type => type.ToLowerInvariant()).ToFrozenSet(StringComparer.OrdinalIgnoreCase);
  }

  public string GetDefaultMessageTemplate(string errorCode)
  {
    return $"'{{PropertyName}}' must be one of the following: {string.Join(", ", _algorithms)}.";
  }

  public bool IsValid(ValidationContext<T> context, string value)
  {
    return _algorithms.Contains(value);
  }
}
