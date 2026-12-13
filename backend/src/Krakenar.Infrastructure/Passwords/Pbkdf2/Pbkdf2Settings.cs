using FluentValidation;
using Microsoft.AspNetCore.Cryptography.KeyDerivation;

namespace Krakenar.Infrastructure.Passwords.Pbkdf2;

public sealed record Pbkdf2Settings
{
  public const string SectionKey = "Passwords:Pbkdf2";

  public KeyDerivationPrf Algorithm { get; set; } = KeyDerivationPrf.HMACSHA256;
  public int Iterations { get; set; } = 600000;
  public int SaltLength { get; set; } = 32;
  public int? HashLength { get; set; }

  public class Validator : AbstractValidator<Pbkdf2Settings>
  {
    public Validator()
    {
      RuleFor(x => x.Algorithm).IsInEnum();
      RuleFor(x => x.Iterations).InclusiveBetween(1, 10000000);
      RuleFor(x => x.SaltLength).InclusiveBetween(16, 128);
      RuleFor(x => x.HashLength).InclusiveBetween(16, 128);
    }
  }
}
