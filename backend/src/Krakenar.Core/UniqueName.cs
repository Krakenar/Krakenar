using FluentValidation;
using Krakenar.Contracts.Settings;
using Krakenar.Core.Validation;

namespace Krakenar.Core;

public sealed class UniqueName
{
  public const int MaximumLength = byte.MaxValue;

  public string Value { get; }
  public string Normalized => Normalize(Value);

  public UniqueName(IUniqueNameSettings uniqueNameSettings, string value)
  {
    Value = value.Trim();
    new Validator(uniqueNameSettings).ValidateAndThrow(this);
  }

  public static string Normalize(string value) => value.Trim().ToUpperInvariant();

  public override bool Equals(object? obj) => obj is UniqueName uniqueName && uniqueName.Value == Value;
  public override int GetHashCode() => Value.GetHashCode();
  public override string ToString() => Value;

  private sealed class Validator : AbstractValidator<UniqueName>
  {
    public Validator(IUniqueNameSettings uniqueNameSettings)
    {
      RuleFor(x => x.Value).UniqueName(uniqueNameSettings);
    }
  }
}
