using FluentValidation;
using Krakenar.Core.Validation;
using Logitar;

namespace Krakenar.Web.Settings;

internal sealed class TokenSettings
{
  private const string SectionKey = "Tokens";

  public string SigningKey { get; set; } = string.Empty;
  public AccessTokenSettings AccessToken { get; set; } = new();

  public static TokenSettings Initialize(IConfiguration? configuration = null)
  {
    TokenSettings settings = new();
    configuration?.GetSection(SectionKey).Bind(settings);

    settings.SigningKey = EnvironmentHelper.GetString("TOKENS_SIGNING_KEY", settings.SigningKey);
    settings.AccessToken.Type = EnvironmentHelper.GetString("TOKENS_ACCESS_TYPE", settings.AccessToken.Type);
    settings.AccessToken.LifetimeSeconds = EnvironmentHelper.GetInt32("TOKENS_ACCESS_LIFETIME_SECONDS", settings.AccessToken.LifetimeSeconds);

    new Validator().ValidateAndThrow(settings);

    return settings;
  }

  private sealed class Validator : AbstractValidator<TokenSettings>
  {
    public Validator()
    {
      RuleFor(x => x.SigningKey).SigningKey();
      RuleFor(x => x.AccessToken).SetValidator(new AccessTokenSettings.Validator());
    }
  }
}
