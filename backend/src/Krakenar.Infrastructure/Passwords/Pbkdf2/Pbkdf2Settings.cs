using FluentValidation;
using Microsoft.AspNetCore.Cryptography.KeyDerivation;
using Microsoft.Extensions.Configuration;

namespace Krakenar.Infrastructure.Passwords.Pbkdf2;

public sealed record Pbkdf2Settings
{
  private const string SectionKey = "Passwords:Pbkdf2";

  public KeyDerivationPrf Algorithm { get; set; } = KeyDerivationPrf.HMACSHA256;
  public int Iterations { get; set; } = 600000;
  public int SaltLength { get; set; } = 32;
  public int? HashLength { get; set; }

  public static Pbkdf2Settings Initialize(IConfiguration? configuration = null)
  {
    Pbkdf2Settings settings = new();
    configuration?.GetSection(SectionKey).Bind(settings);

    new Validator().ValidateAndThrow(settings);

    return settings;
  }

  private sealed class Validator : AbstractValidator<Pbkdf2Settings>
  {
    public Validator()
    {
      RuleFor(x => x.Algorithm).IsInEnum();
      RuleFor(x => x.Iterations).InclusiveBetween(Pbkdf2Constants.MinimumIterations, Pbkdf2Constants.MaximumIterations);
      RuleFor(x => x.SaltLength).InclusiveBetween(Pbkdf2Constants.MinimumSaltLength, Pbkdf2Constants.MaximumSaltLength);
      RuleFor(x => x.HashLength).InclusiveBetween(Pbkdf2Constants.MinimumHashLength, Pbkdf2Constants.MaximumHashLength);
    }
  }
}
