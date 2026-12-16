using FluentValidation;
using Krakenar.Core.Validation;

namespace Krakenar.Web.Settings;

internal sealed class TokenSettings
{
  public const string SectionKey = "Tokens";

  public string SigningKey { get; set; } = string.Empty;
  public AccessTokenSettings AccessToken { get; set; } = new();

  public sealed class Validator : AbstractValidator<TokenSettings>
  {
    public Validator()
    {
      RuleFor(x => x.SigningKey).SigningKey();
      RuleFor(x => x.AccessToken).SetValidator(new AccessTokenSettings.Validator());
    }
  }
}
