using FluentValidation;

namespace Krakenar.Web.Settings;

internal sealed record CookiesSettings
{
  public const string SectionKey = "Cookies";

  public RefreshTokenCookieSettings RefreshToken { get; set; } = new();
  public SessionCookieSettings Session { get; set; } = new();

  public sealed class Validator : AbstractValidator<CookiesSettings>
  {
    public Validator()
    {
      RuleFor(x => x.RefreshToken).SetValidator(new RefreshTokenCookieSettings.Validator());
      RuleFor(x => x.Session).SetValidator(new SessionCookieSettings.Validator());
    }
  }
}
