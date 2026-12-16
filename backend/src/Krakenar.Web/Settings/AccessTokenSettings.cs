using FluentValidation;

namespace Krakenar.Web.Settings;

internal sealed record AccessTokenSettings
{
  public string Type { get; set; } = "at+jwt";
  public int LifetimeSeconds { get; set; } = 300;

  public sealed class Validator : AbstractValidator<AccessTokenSettings>
  {
    public Validator()
    {
      RuleFor(x => x.Type).NotEmpty();
      RuleFor(x => x.LifetimeSeconds).GreaterThan(0);
    }
  }
}
