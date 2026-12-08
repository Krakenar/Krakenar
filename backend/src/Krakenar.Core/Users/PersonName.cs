using FluentValidation;
using Krakenar.Core.Validation;
using Logitar;

namespace Krakenar.Core.Users;

public sealed class PersonName
{
  public const int MaximumLength = byte.MaxValue;

  public string Value { get; }

  public PersonName(string value)
  {
    Value = value.Trim();
    new Validator().ValidateAndThrow(this);
  }

  public static string? BuildFullName(params string?[] names)
  {
    return string.Join(' ', names.SelectMany(name => name?.Split(' ') ?? []).Where(name => !string.IsNullOrEmpty(name))).CleanTrim();
  }
  public static PersonName? TryCreate(string? value) => string.IsNullOrWhiteSpace(value) ? null : new(value);

  public override bool Equals(object? obj) => obj is PersonName personName && personName.Value == Value;
  public override int GetHashCode() => Value.GetHashCode();
  public override string ToString() => Value;

  private sealed class Validator : AbstractValidator<PersonName>
  {
    public Validator()
    {
      RuleFor(x => x.Value).PersonName();
    }
  }
}
