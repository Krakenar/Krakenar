using FluentValidation;
using Krakenar.Contracts.Settings;
using Krakenar.Core.Settings.Validators;
using Microsoft.Extensions.Configuration;

namespace Krakenar.Core.Settings;

public sealed record UniqueNameSettings : IUniqueNameSettings
{
  private const string SectionKey = "UniqueNames";

  public string? AllowedCharacters { get; } = "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789-._@+";

  public UniqueNameSettings(string? allowedCharacters = null)
  {
    AllowedCharacters = allowedCharacters;
    new UniqueNameSettingsValidator().ValidateAndThrow(this);
  }

  public static UniqueNameSettings Create(IUniqueNameSettings uniqueName) => new(uniqueName.AllowedCharacters);

  public static UniqueNameSettings Initialize(IConfiguration? configuration = null)
  {
    UniqueNameSettingsDto settings = new();
    configuration?.GetSection(SectionKey).Bind(settings);
    return UniqueNameSettings.Create(settings);
  }
}
