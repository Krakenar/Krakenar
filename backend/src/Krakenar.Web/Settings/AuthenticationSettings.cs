using FluentValidation;

namespace Krakenar.Web.Settings;

internal sealed record AuthenticationSettings
{
  public const string SectionKey = "Authentication";

  public AccessTokenSettings AccessToken { get; set; } = new();
  public bool EnableBasic { get; set; }

  public sealed class Validator : AbstractValidator<AuthenticationSettings>
  {
    public Validator()
    {
      RuleFor(x => x.AccessToken).SetValidator(new AccessTokenSettings.Validator());
    }
  }
}
