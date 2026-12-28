using FluentValidation;
using Krakenar.Contracts.ApiKeys;

namespace Krakenar.Core.ApiKeys.Validators;

public sealed class AuthenticateApiKeyValidator : AbstractValidator<AuthenticateApiKeyPayload>
{
  public AuthenticateApiKeyValidator()
  {
    RuleFor(x => x.XApiKey).NotEmpty().Length(XApiKey.EncodedLength);
  }
}
