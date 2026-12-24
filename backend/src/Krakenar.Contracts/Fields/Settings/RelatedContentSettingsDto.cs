namespace Krakenar.Contracts.Fields.Settings;

public interface IRelatedContentSettings
{
  Guid ContentTypeId { get; }
  bool IsMultiple { get; }
}

public record RelatedContentSettingsDto : IRelatedContentSettings
{
  public Guid ContentTypeId { get; set; }
  public bool IsMultiple { get; set; }

  public RelatedContentSettingsDto()
  {
  }

  public RelatedContentSettingsDto(IRelatedContentSettings relatedContent) : this(relatedContent.ContentTypeId, relatedContent.IsMultiple)
  {
  }

  public RelatedContentSettingsDto(Guid contentTypeId, bool isMultiple = false)
  {
    ContentTypeId = contentTypeId;
    IsMultiple = isMultiple;
  }
}
