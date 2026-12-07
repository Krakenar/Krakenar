using Krakenar.Contracts.Settings;

namespace Krakenar;

public record FakeUniqueNameSettings : IUniqueNameSettings
{
  public const string DefaultAllowedCharacters = "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789-._@+";

  public string? AllowedCharacters { get; init; } = DefaultAllowedCharacters;
}
