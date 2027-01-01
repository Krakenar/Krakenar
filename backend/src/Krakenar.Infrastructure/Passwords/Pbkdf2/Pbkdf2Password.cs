using Krakenar.Core.Passwords;
using Microsoft.AspNetCore.Cryptography.KeyDerivation;

namespace Krakenar.Infrastructure.Passwords.Pbkdf2;

public sealed class Pbkdf2Password : Password
{
  public const string Key = "PBKDF2";

  private readonly KeyDerivationPrf _algorithm;
  private readonly int _iterations;
  private readonly byte[] _salt;
  private readonly byte[] _hash;

  public Pbkdf2Password(string password, KeyDerivationPrf algorithm, int iterations, int saltLength, int? hashLength = null)
  {
    ValidateParameters(algorithm, iterations, saltLength, hashLength ?? saltLength);

    _algorithm = algorithm;
    _iterations = iterations;
    _salt = RandomNumberGenerator.GetBytes(saltLength);
    _hash = ComputeHash(password, hashLength ?? saltLength);
  }

  private Pbkdf2Password(KeyDerivationPrf algorithm, int iterations, byte[] salt, byte[] hash)
  {
    ValidateParameters(algorithm, iterations, salt.Length, hash.Length);

    _algorithm = algorithm;
    _iterations = iterations;
    _salt = salt;
    _hash = hash;
  }

  private static void ValidateParameters(KeyDerivationPrf algorithm, int iterations, int saltLength, int hashLength)
  {
    if (!Enum.IsDefined(algorithm))
    {
      throw new ArgumentOutOfRangeException(nameof(algorithm));
    }

    ArgumentOutOfRangeException.ThrowIfLessThan(iterations, Pbkdf2Constants.MinimumIterations);
    ArgumentOutOfRangeException.ThrowIfGreaterThan(iterations, Pbkdf2Constants.MaximumIterations);

    ArgumentOutOfRangeException.ThrowIfLessThan(saltLength, Pbkdf2Constants.MinimumSaltLength);
    ArgumentOutOfRangeException.ThrowIfGreaterThan(saltLength, Pbkdf2Constants.MaximumSaltLength);

    ArgumentOutOfRangeException.ThrowIfLessThan(hashLength, Pbkdf2Constants.MinimumHashLength);
    ArgumentOutOfRangeException.ThrowIfGreaterThan(hashLength, Pbkdf2Constants.MaximumHashLength);
  }

  public static Pbkdf2Password Decode(string password)
  {
    string[] values = password.Split(Separator);
    if (values.Length != 5 || values.First() != Key)
    {
      throw new ArgumentException("The value is not a valid PBKDF2 password.", nameof(password));
    }

    return new Pbkdf2Password(
      Enum.Parse<KeyDerivationPrf>(values[1]),
      int.Parse(values[2], CultureInfo.InvariantCulture),
      Convert.FromBase64String(values[3]),
      Convert.FromBase64String(values[4]));
  }

  public override string Encode() => string.Join(
    Separator,
    Key,
    _algorithm,
    _iterations,
    Convert.ToBase64String(_salt),
    Convert.ToBase64String(_hash));

  public override bool IsMatch(string password)
  {
    byte[] hash = ComputeHash(password);
    try
    {
      return CryptographicOperations.FixedTimeEquals(_hash, hash);
    }
    finally
    {
      CryptographicOperations.ZeroMemory(hash);
    }
  }

  private byte[] ComputeHash(string password, int? length = null)
  {
    return KeyDerivation.Pbkdf2(password, _salt, _algorithm, _iterations, length ?? _hash.Length);
  }

  public override bool Equals(object? obj) => obj is Pbkdf2Password password
    && password._algorithm == _algorithm
    && password._iterations == _iterations
    && password._salt.SequenceEqual(_salt)
    && CryptographicOperations.FixedTimeEquals(password._hash, _hash);
  public override int GetHashCode()
  {
    HashCode hash = new();
    hash.Add(_algorithm);
    hash.Add(_iterations);
    hash.AddBytes(_salt);
    hash.AddBytes(_hash);
    return hash.ToHashCode();
  }
  public override string ToString() => Key;
}
