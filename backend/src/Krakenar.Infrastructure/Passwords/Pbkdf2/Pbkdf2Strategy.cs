using Krakenar.Core.Passwords;
using Microsoft.Extensions.Options;

namespace Krakenar.Infrastructure.Passwords.Pbkdf2;

public sealed class Pbkdf2Strategy : IPasswordStrategy
{
  private readonly Pbkdf2Settings _settings;

  public string Key => Pbkdf2Password.Key;

  public Pbkdf2Strategy(IOptions<Pbkdf2Settings> settings)
  {
    _settings = settings.Value;
  }

  public Password Decode(string password) => Pbkdf2Password.Decode(password);

  public Password Hash(string password) => new Pbkdf2Password(password, _settings.Algorithm, _settings.Iterations, _settings.SaltLength, _settings.HashLength);
}
