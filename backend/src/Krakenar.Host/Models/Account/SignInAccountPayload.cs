using FluentValidation;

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
      RuleFor(x => x.Username).NotEmpty();
      RuleFor(x => x.Password).NotEmpty();
    }
  }
}
