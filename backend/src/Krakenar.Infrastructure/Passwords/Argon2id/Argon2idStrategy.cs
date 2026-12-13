using Krakenar.Core.Passwords;
using Microsoft.Extensions.Options;

namespace Krakenar.Infrastructure.Passwords.Argon2id;

public sealed class Argon2idStrategy : IPasswordStrategy
{
  private readonly Argon2idSettings _settings;

  public string Key => Argon2idPassword.Key;

  public Argon2idStrategy(IOptions<Argon2idSettings> settings)
  {
    _settings = settings.Value;
  }

  public Password Decode(string password) => Argon2idPassword.Decode(password);

  public Password Hash(string password) => new Argon2idPassword(
    password,
    _settings.MemorySize,
    _settings.Iterations,
    _settings.DegreeOfParallelism,
    _settings.SaltLength,
    _settings.HashLength);
}
