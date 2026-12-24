using FluentValidation;
using Krakenar.Contracts.Settings;
using Krakenar.Core.Settings.Validators;
using Microsoft.Extensions.Configuration;

namespace Krakenar.Core.Settings;

public sealed record PasswordSettings : IPasswordSettings
{
  private const string SectionKey = "Passwords";

  public int RequiredLength { get; }
  public int RequiredUniqueChars { get; }
  public bool RequireNonAlphanumeric { get; }
  public bool RequireLowercase { get; }
  public bool RequireUppercase { get; }
  public bool RequireDigit { get; }
  public string HashingStrategy { get; }

  public PasswordSettings(
    int requiredLength = 8,
    int requiredUniqueChars = 8,
    bool requireNonAlphanumeric = true,
    bool requireLowercase = true,
    bool requireUppercase = true,
    bool requireDigit = true,
    string hashingStrategy = "PBKDF2")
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

  public static PasswordSettings Create(IPasswordSettings password) => new(
    password.RequiredLength,
    password.RequiredUniqueChars,
    password.RequireNonAlphanumeric,
    password.RequireLowercase,
    password.RequireUppercase,
    password.RequireDigit,
    password.HashingStrategy);

  public static PasswordSettings Initialize(IConfiguration? configuration = null)
  {
    PasswordSettingsDto settings = new();
    configuration?.GetSection(SectionKey).Bind(settings);
    return PasswordSettings.Create(settings);
  }
}
