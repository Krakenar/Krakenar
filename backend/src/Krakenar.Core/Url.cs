using FluentValidation;
using Krakenar.Core.Validation;

namespace Krakenar.Core;

public sealed class Url
{
  public const int MaximumLength = 2048;

  public Uri Uri { get; }
  public string Value { get; }

  public Url(Uri uri)
  {
    Uri = uri;
    Value = uri.ToString();
    new Validator().ValidateAndThrow(this);
  }

  public Url(string value)
  {
    Value = value.Trim();
    new Validator().ValidateAndThrow(this);

    Uri = new Uri(Value, UriKind.Absolute);
  }

  public static Url? TryCreate(string? value) => string.IsNullOrWhiteSpace(value) ? null : new(value);

  public override bool Equals(object? obj) => obj is Url url && url.Value == Value;
  public override int GetHashCode() => Value.GetHashCode();
  public override string ToString() => Value;

  private sealed class Validator : AbstractValidator<Url>
  {
    public Validator()
    {
      RuleFor(x => x.Value).Url();
    }
  }
}
