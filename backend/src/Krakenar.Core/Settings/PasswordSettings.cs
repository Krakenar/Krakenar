using FluentValidation;
using Krakenar.Contracts.Settings;
using Krakenar.Core.Settings.Validators;
using Microsoft.Extensions.Configuration;

namespace Krakenar.Core.Settings;

public sealed record PasswordSettings : IPasswordSettings
{
  private const string SectionKey = "Passwords";

  public int RequiredLength { get; } = 8;
  public int RequiredUniqueChars { get; } = 8;
  public bool RequireNonAlphanumeric { get; } = true;
  public bool RequireLowercase { get; } = true;
  public bool RequireUppercase { get; } = true;
  public bool RequireDigit { get; } = true;
  public string HashingStrategy { get; } = "PBKDF2";

  public PasswordSettings()
  {
  }

  public PasswordSettings(IPasswordSettings settings) : this(
    settings.RequiredLength,
    settings.RequiredUniqueChars,
    settings.RequireNonAlphanumeric,
    settings.RequireLowercase,
    settings.RequireUppercase,
    settings.RequireDigit,
    settings.HashingStrategy)
  {
  }

  public PasswordSettings(
    int requiredLength,
    int requiredUniqueChars,
    bool requireNonAlphanumeric,
    bool requireLowercase,
    bool requireUppercase,
    bool requireDigit,
    string hashingStrategy)
  {
    RequiredLength = requiredLength;
    RequiredUniqueChars = requiredUniqueChars;
    RequireNonAlphanumeric = requireNonAlphanumeric;
    RequireLowercase = requireLowercase;
    RequireUppercase = requireUppercase;
    RequireDigit = requireDigit;
    HashingStrategy = hashingStrategy;
    new PasswordSettingsValidator().ValidateAndThrow(this);
  }

  public static PasswordSettings Initialize(IConfiguration? configuration = null)
  {
    PasswordSettingsDto settings = configuration?.GetSection(SectionKey).Get<PasswordSettingsDto>() ?? new();
    return new PasswordSettings(settings);
  }
}
