using FluentValidation;

namespace Krakenar.Infrastructure.Encryption;

public sealed record EncryptionSettings
{
  public const int KeySize = 32;
  public const string SectionKey = "Encryption";

  public string Key { get; set; } = string.Empty;

  public sealed class Validator : AbstractValidator<EncryptionSettings>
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
