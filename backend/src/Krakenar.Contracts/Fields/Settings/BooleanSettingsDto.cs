namespace Krakenar.Contracts.Fields.Settings;

public interface IBooleanSettings;

public record BooleanSettingsDto : IBooleanSettings
{
  public BooleanSettingsDto()
  {
  }

  public BooleanSettingsDto(IBooleanSettings _) : this()
  {
  }
}
