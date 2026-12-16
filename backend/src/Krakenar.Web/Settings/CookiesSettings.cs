using FluentValidation;

namespace Krakenar.Web.Settings;

internal sealed record CookiesSettings
{
  private const string SectionKey = "Cookies";

  public RefreshTokenCookieSettings RefreshToken { get; set; } = new();
  public SessionCookieSettings Session { get; set; } = new();

  public static CookiesSettings Initialize(IConfiguration? configuration = null)
  {
    CookiesSettings settings = new();
    configuration?.GetSection(SectionKey).Bind(settings);

    new Validator().ValidateAndThrow(settings);

    return settings;
  }

  private sealed class Validator : AbstractValidator<CookiesSettings>
  {
    public Validator()
    {
      RuleFor(x => x.RefreshToken).SetValidator(new RefreshTokenCookieSettings.Validator());
      RuleFor(x => x.Session).SetValidator(new SessionCookieSettings.Validator());
    }
  }
}
