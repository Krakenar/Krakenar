using FluentValidation;

namespace Krakenar.Web.Settings;

internal sealed record SessionCookieSettings
{
  public SameSiteMode SameSite { get; set; } = SameSiteMode.Strict;

  public sealed class Validator : AbstractValidator<SessionCookieSettings>
  {
    public Validator()
    {
      RuleFor(x => x.SameSite).IsInEnum();
    }
  }
}
