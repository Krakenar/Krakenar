using Krakenar.Core.Passwords;

namespace Krakenar.Infrastructure.Passwords.Argon2id;

public sealed class Argon2idPassword : Password
{
  public const string Key = "Argon2id";
  public const string Version = "19";

  private readonly int _memorySize;
  private readonly int _iterations;
  private readonly int _degreeOfParallelism;
  private readonly byte[] _salt;
  private readonly byte[] _hash;

  public Argon2idPassword(string password, int memorySize, int iterations, int degreeOfParallelism, int saltLength, int? hashLength = null)
  {
    ValidateParameters(memorySize, iterations, degreeOfParallelism, saltLength, hashLength ?? saltLength);

    _memorySize = memorySize;
    _iterations = iterations;
    _degreeOfParallelism = degreeOfParallelism;
    _salt = RandomNumberGenerator.GetBytes(saltLength);
    _hash = ComputeHash(password, hashLength ?? saltLength);
  }

  private Argon2idPassword(int memorySize, int iterations, int degreeOfParallelism, byte[] salt, byte[] hash)
  {
    ValidateParameters(memorySize, iterations, degreeOfParallelism, salt.Length, hash.Length);

    _memorySize = memorySize;
    _iterations = iterations;
    _degreeOfParallelism = degreeOfParallelism;
    _salt = salt;
    _hash = hash;
  }

  private static void ValidateParameters(int memorySize, int iterations, int degreeOfParallelism, int saltLength, int hashLength)
  {
    ArgumentOutOfRangeException.ThrowIfLessThan(degreeOfParallelism, Argon2idConstants.MinimumDegreeOfParallelism);
    ArgumentOutOfRangeException.ThrowIfGreaterThan(degreeOfParallelism, Argon2idConstants.MaximumDegreeOfParallelism);

    ArgumentOutOfRangeException.ThrowIfLessThan(memorySize, Argon2idConstants.MinimumMemorySize * degreeOfParallelism);
    ArgumentOutOfRangeException.ThrowIfGreaterThan(memorySize, Argon2idConstants.MaximumMemorySize);

    ArgumentOutOfRangeException.ThrowIfLessThan(iterations, Argon2idConstants.MinimumIterations);
    ArgumentOutOfRangeException.ThrowIfGreaterThan(iterations, Argon2idConstants.MaximumIterations);

    ArgumentOutOfRangeException.ThrowIfLessThan(saltLength, Argon2idConstants.MinimumSaltLength);
    ArgumentOutOfRangeException.ThrowIfGreaterThan(saltLength, Argon2idConstants.MaximumSaltLength);

    ArgumentOutOfRangeException.ThrowIfLessThan(hashLength, Argon2idConstants.MinimumHashLength);
    ArgumentOutOfRangeException.ThrowIfGreaterThan(hashLength, Argon2idConstants.MaximumHashLength);
  }

  public static Argon2idPassword Decode(string password)
  {
    string[] values = password.Split(Separator);
    if (values.Length != 7 || values[0] != Key || values[1] != Version)
    {
      throw new ArgumentException("The value is not a valid Argon2id password.", nameof(password));
    }

    return new Argon2idPassword(
      int.Parse(values[2], CultureInfo.InvariantCulture),
      int.Parse(values[3], CultureInfo.InvariantCulture),
      int.Parse(values[4], CultureInfo.InvariantCulture),
      Convert.FromBase64String(values[5]),
      Convert.FromBase64String(values[6]));
  }

  public override string Encode() => string.Join(
    Separator,
    Key,
    Version,
    _memorySize.ToString(CultureInfo.InvariantCulture),
    _iterations.ToString(CultureInfo.InvariantCulture),
    _degreeOfParallelism.ToString(CultureInfo.InvariantCulture),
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
    byte[] bytes = Encoding.UTF8.GetBytes(password);
    try
    {
      using Konscious.Security.Cryptography.Argon2id argon2 = new(bytes)
      {
        Salt = _salt,
        MemorySize = _memorySize,
        Iterations = _iterations,
        DegreeOfParallelism = _degreeOfParallelism
      };
      return argon2.GetBytes(length ?? _hash.Length);
    }
    finally
    {
      CryptographicOperations.ZeroMemory(bytes);
    }
  }

  public override bool Equals(object? obj) => obj is Argon2idPassword password
    && password._memorySize == _memorySize
    && password._iterations == _iterations
    && password._degreeOfParallelism == _degreeOfParallelism
    && password._salt.SequenceEqual(_salt)
    && CryptographicOperations.FixedTimeEquals(password._hash, _hash);
  public override int GetHashCode()
  {
    HashCode hash = new();
    hash.Add(_memorySize);
    hash.Add(_iterations);
    hash.Add(_degreeOfParallelism);
    hash.AddBytes(_salt);
    hash.AddBytes(_hash);
    return hash.ToHashCode();
  }
  public override string ToString() => Key;
}
