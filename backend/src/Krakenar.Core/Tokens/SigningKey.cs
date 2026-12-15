using FluentValidation;

namespace Krakenar.Core.Tokens;

public sealed class SigningKey
{
  public const int MinimumLength = 256 / 8;
  public const int MaximumLength = 512 / 8;

  public string Value { get; }

  public SigningKey(string value)
  {
    Value = value.Trim();
    new Validator().ValidateAndThrow(this);
  }

  public static SigningKey? TryCreate(string? value) => string.IsNullOrWhiteSpace(value) ? null : new(value);

  public override bool Equals(object? obj) => obj is SigningKey key && key.Value == Value;
  public override int GetHashCode() => Value.GetHashCode();
  public override string ToString() => Value;

  private sealed class Validator : AbstractValidator<SigningKey>
  {
    public Validator()
    {
      // NOTE(fpion): signing keys should be encrypted.
      // An encrypted string cannot be shorter than the original.
      // We cannot verify the maximum length because it is encrypted.
      RuleFor(x => x.Value).NotEmpty().MinimumLength(MinimumLength);
    }
  }
}
