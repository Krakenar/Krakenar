using FluentValidation;
using Krakenar.Core.Validation;
using Logitar.Security.Claims;
using System.Collections.Frozen;

namespace Krakenar.Core.Users;

public sealed class Gender
{
  public const int MaximumLength = byte.MaxValue;

  private static readonly FrozenSet<string> _knownValues = new string[] { Genders.Female, Genders.Male }.ToFrozenSet(StringComparer.OrdinalIgnoreCase);
  public static IReadOnlyCollection<string> KnownValues => _knownValues.ToList().AsReadOnly();

  public string Value { get; }

  public Gender(string value)
  {
    Value = Format(value);
    new Validator().ValidateAndThrow(this);
  }

  public static bool IsKnown(string value) => _knownValues.Contains(value.Trim());
  public static Gender? TryCreate(string? value) => string.IsNullOrWhiteSpace(value) ? null : new(value);

  private static string Format(string value)
  {
    value = value.Trim();
    return IsKnown(value) ? value.ToLowerInvariant() : value;
  }

  public override bool Equals(object? obj) => obj is Gender gender && gender.Value == Value;
  public override int GetHashCode() => Value.GetHashCode();
  public override string ToString() => Value;

  private sealed class Validator : AbstractValidator<Gender>
  {
    public Validator()
    {
      RuleFor(x => x.Value).Gender();
    }
  }
}
