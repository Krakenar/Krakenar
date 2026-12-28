using FluentValidation;
using Krakenar.Core.Validation;

namespace Krakenar.Web.Settings;

internal sealed record AccessTokenSettings
{
  public string Type { get; set; } = "at+jwt";
  public int LifetimeSeconds { get; set; } = 300;

  public sealed class Validator : AbstractValidator<AccessTokenSettings>
  {
    public Validator()
    {
      RuleFor(x => x.Type).TokenType();
      RuleFor(x => x.LifetimeSeconds).TokenLifetime();
    }
  }
}
