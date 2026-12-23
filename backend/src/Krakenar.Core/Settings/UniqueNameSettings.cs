using FluentValidation;
using Krakenar.Contracts.Settings;
using Krakenar.Core.Settings.Validators;
using Microsoft.Extensions.Configuration;

namespace Krakenar.Core.Settings;

public sealed record UniqueNameSettings : IUniqueNameSettings
{
  private const string SectionKey = "UniqueNames";

  public string? AllowedCharacters { get; } = "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789-._@+";

  public UniqueNameSettings()
  {
  }

  public UniqueNameSettings(IUniqueNameSettings settings) : this(settings.AllowedCharacters)
  {
  }

  public UniqueNameSettings(string? allowedCharacters)
  {
    AllowedCharacters = allowedCharacters;
    new UniqueNameSettingsValidator().ValidateAndThrow(this);
  }

  public static UniqueNameSettings Initialize(IConfiguration? configuration = null)
  {
    UniqueNameSettingsDto settings = configuration?.GetSection(SectionKey).Get<UniqueNameSettingsDto>() ?? new();
    return new UniqueNameSettings(settings);
  }
}
