using FluentValidation;
using Krakenar.Contracts;

namespace Krakenar.Client.Validators;

internal class RequestOptionsValidator : AbstractValidator<IRequestOptions>
{
  public RequestOptionsValidator()
  {
    When(x => x.Basic is not null, () => RuleFor(x => x.Basic!).SetValidator(new CredentialsValidator()));
    RuleFor(x => x).Must(HaveAtMostOneAuthenticationMethod)
      .WithErrorCode("AuthenticationMethodValidator")
      .WithMessage("Only one authentication method may be specified.");
  }

  private static bool HaveAtMostOneAuthenticationMethod(IRequestOptions options)
  {
    int count = 0;
    if (options.ApiKey is not null)
    {
      count++;
    }
    if (options.Basic is not null)
    {
      count++;
    }
    if (options.Bearer is not null)
    {
      count++;
    }
    return count <= 1;
  }
}
