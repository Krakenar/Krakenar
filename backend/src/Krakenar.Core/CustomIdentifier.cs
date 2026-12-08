using FluentValidation;

namespace Krakenar.Core;

public sealed record CustomIdentifier
{
  public Identifier Key { get; }
  public string Value { get; }

  public CustomIdentifier(Identifier key, string value)
  {
    Key = key;
    Value = value.Trim();
    new Validator().ValidateAndThrow(this);
  }

  private sealed class Validator : AbstractValidator<CustomIdentifier>
  {
    public Validator()
    {
      RuleFor(x => x.Value).NotEmpty().MaximumLength(byte.MaxValue);
    }
  }
}
