using Krakenar.Core;
using Krakenar.Core.Passwords;
using Logitar.Security.Cryptography;

namespace Krakenar.Infrastructure.Passwords;

public class PasswordManager : IPasswordManager
{
  protected virtual IApplicationContext ApplicationContext { get; }
  private readonly Dictionary<string, IPasswordStrategy> _strategies;

  public PasswordManager(IApplicationContext applicationContext, IEnumerable<IPasswordStrategy> strategies)
  {
    ApplicationContext = applicationContext;
    _strategies = strategies.ToDictionary(strategy => strategy.Key, strategy => strategy);
  }

  public virtual Password Decode(string password)
  {
    int index = password.IndexOf(Password.Separator);
    string key = password[..index];
    return GetStrategy(key).Decode(password);
  }

  public virtual Password Generate(int length, out string password)
  {
    password = RandomStringGenerator.GetString(length);
    return Hash(password);
  }
  public virtual Password Generate(string characters, int length, out string password)
  {
    password = RandomStringGenerator.GetString(characters, length);
    return Hash(password);
  }

  public virtual Password GenerateBase64(int length, out string password)
  {
    password = RandomStringGenerator.GetBase64String(length, out _);
    return Hash(password);
  }

  public virtual Password Hash(string password)
  {
    return GetStrategy(ApplicationContext.PasswordSettings.HashingStrategy).Hash(password);
  }

  public virtual void Validate(string password)
  {
    _ = new PasswordInput(ApplicationContext.PasswordSettings, password);
  }

  public virtual Password ValidateAndHash(string password)
  {
    Validate(password);
    return Hash(password);
  }

  public virtual bool Verify(string password, string passwordHash)
  {
    return Decode(passwordHash).IsMatch(password);
  }

  protected virtual IPasswordStrategy GetStrategy(string key)
  {
    return _strategies.GetValueOrDefault(key) ?? throw new PasswordStrategyNotSupportedException(key);
  }
}
