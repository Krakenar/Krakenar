using FluentValidation;
using Logitar;
using Microsoft.Extensions.Configuration;

namespace Krakenar.Infrastructure.Encryption;

public sealed record EncryptionSettings
{
  public const int KeySize = 32;
  private const string SectionKey = "Encryption";

  public string Key { get; set; } = string.Empty;

  public static EncryptionSettings Initialize(IConfiguration? configuration = null)
  {
    EncryptionSettings settings = new();
    configuration?.GetSection(SectionKey).Bind(settings);

    settings.Key = EnvironmentHelper.GetString("ENCRYPTION_KEY", settings.Key);

    new Validator().ValidateAndThrow(settings);

    return settings;
  }

  private sealed class Validator : AbstractValidator<EncryptionSettings>
  {
    public Validator()
    {
      RuleFor(x => x.Key).Cascade(CascadeMode.Stop)
        .NotEmpty()
        .Must(BeAValidKey)
        .WithErrorCode("EncryptionKeyValidator")
        .WithMessage("The encryption key must be a Base64-encoded 256-bit key.");
    }

    private static bool BeAValidKey(string key)
    {
      Span<byte> buffer = stackalloc byte[KeySize];
      return Convert.TryFromBase64String(key, buffer, out int bytes) && bytes == KeySize;
    }
  }
}
