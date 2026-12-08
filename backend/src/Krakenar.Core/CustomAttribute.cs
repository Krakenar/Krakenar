using FluentValidation;

namespace Krakenar.Core;

public sealed record CustomAttribute
{
  public Identifier Key { get; }
  public string Value { get; }

  public CustomAttribute(Identifier key, string value)
  {
    Key = key;
    Value = value.Trim();
    new Validator().ValidateAndThrow(this);
  }

  private sealed class Validator : AbstractValidator<CustomAttribute>
  {
    public Validator()
    {
      RuleFor(x => x.Value).NotEmpty();
    }
  }
}
