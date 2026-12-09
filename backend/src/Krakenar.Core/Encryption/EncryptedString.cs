using FluentValidation;

namespace Krakenar.Core.Encryption;

public sealed class EncryptedString
{
  public string Value { get; }

  public EncryptedString(string value)
  {
    Value = value;
    new Validator().ValidateAndThrow(this);
  }

  public override bool Equals(object? obj) => obj is EncryptedString encrypted && encrypted.Value == Value;
  public override int GetHashCode() => Value.GetHashCode();
  public override string ToString() => Value;

  private sealed class Validator : AbstractValidator<EncryptedString>
  {
    public Validator()
    {
      RuleFor(x => x.Value).NotEmpty();
    }
  }
}
