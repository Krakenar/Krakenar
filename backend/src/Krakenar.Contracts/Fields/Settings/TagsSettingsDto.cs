namespace Krakenar.Contracts.Fields.Settings;

public interface ITagsSettings;

public record TagsSettingsDto : ITagsSettings
{
  public TagsSettingsDto()
  {
  }

  public TagsSettingsDto(ITagsSettings _) : this()
  {
  }
}
