namespace Krakenar.Contracts.Settings;

public interface IUniqueNameSettings
{
  string? AllowedCharacters { get; }
}

public record UniqueNameSettingsDto : IUniqueNameSettings
{
  public string? AllowedCharacters { get; set; } = "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789-._@+";

  public UniqueNameSettingsDto()
  {
  }

  public UniqueNameSettingsDto(IUniqueNameSettings settings) : this(settings.AllowedCharacters)
  {
  }

  public UniqueNameSettingsDto(string? allowedCharacters)
  {
    AllowedCharacters = allowedCharacters;
  }
}
