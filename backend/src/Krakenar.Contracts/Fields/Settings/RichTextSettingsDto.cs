using MediaTypeNames = System.Net.Mime.MediaTypeNames;

namespace Krakenar.Contracts.Fields.Settings;

public interface IRichTextSettings
{
  string ContentType { get; }
  int? MinimumLength { get; }
  int? MaximumLength { get; }
}

public record RichTextSettingsDto : IRichTextSettings
{
  public string ContentType { get; set; } = MediaTypeNames.Text.Plain;
  public int? MinimumLength { get; set; }
  public int? MaximumLength { get; set; }

  public RichTextSettingsDto()
  {
  }

  public RichTextSettingsDto(IRichTextSettings richText) : this(richText.ContentType, richText.MinimumLength, richText.MaximumLength)
  {
  }

  public RichTextSettingsDto(string contentType, int? minimumLength, int? maximumLength)
  {
    ContentType = contentType;
    MinimumLength = minimumLength;
    MaximumLength = maximumLength;
  }
}
