using FluentValidation;

namespace Krakenar.Host.Models.Account;

public sealed record GetTokenPayload
{
  [JsonPropertyName("refresh_token")]
  public string? RefreshToken { get; set; }

  [JsonPropertyName("credentials")]
  public SignInAccountPayload? Credentials { get; set; }

  public GetTokenPayload()
  {
  }

  public GetTokenPayload(string refreshToken)
  {
    RefreshToken = refreshToken;
  }

  public GetTokenPayload(SignInAccountPayload credentials)
  {
    Credentials = credentials;
  }

  internal sealed class Validator : AbstractValidator<GetTokenPayload>
  {
    public Validator()
    {
      When(x => x.Credentials is not null, () => RuleFor(x => x.Credentials!).SetValidator(new SignInAccountPayload.Validator()));
      When(x => !string.IsNullOrWhiteSpace(x.RefreshToken), () => RuleFor(x => x.RefreshToken!).Length(Core.Sessions.RefreshToken.EncodedLength));
      RuleFor(x => x).Must(BeAValidPayload)
        .WithErrorCode("GetTokenValidator")
        .WithMessage("Exactly one of refresh token or credentials must be specified.");
    }

    private static bool BeAValidPayload(GetTokenPayload payload) => (string.IsNullOrWhiteSpace(payload.RefreshToken) && payload.Credentials is not null)
      || (!string.IsNullOrWhiteSpace(payload.RefreshToken) && payload.Credentials is null);
  }
}
