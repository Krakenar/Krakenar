using FluentValidation;
using Krakenar.Core;

namespace Krakenar.Host.Models.Account;

public sealed record SignInAccountPayload
{
  public string Username { get; set; } = string.Empty;
  public string Password { get; set; } = string.Empty;

  public SignInAccountPayload()
  {
  }

  public SignInAccountPayload(string username, string password)
  {
    Username = username;
    Password = password;
  }

  internal sealed class Validator : AbstractValidator<SignInAccountPayload>
  {
    public Validator()
    {
      RuleFor(x => x.Username).NotEmpty().MaximumLength(UniqueName.MaximumLength);
      RuleFor(x => x.Password).NotEmpty().MaximumLength(Core.Passwords.Password.MaximumLength);
    }
  }
}
