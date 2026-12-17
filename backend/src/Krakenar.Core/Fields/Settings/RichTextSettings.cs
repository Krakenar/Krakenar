using FluentValidation;
using Krakenar.Contracts.Fields;
using Krakenar.Contracts.Fields.Settings;
using Krakenar.Core.Fields.Validators;
using MediaTypeNames = System.Net.Mime.MediaTypeNames;

namespace Krakenar.Core.Fields.Settings;

public sealed record RichTextSettings : FieldTypeSettings, IRichTextSettings
{
  [JsonIgnore]
  public override DataType DataType { get; } = DataType.RichText;

  public string ContentType { get; }
  public int? MinimumLength { get; }
  public int? MaximumLength { get; }

  public RichTextSettings(string contentType, int? minimumLength = null, int? maximumLength = null)
  {
    ContentType = Format(contentType);
    MinimumLength = minimumLength;
    MaximumLength = maximumLength;
    new RichTextSettingsValidator().ValidateAndThrow(this);
  }

  public static RichTextSettings Create() => new(MediaTypeNames.Text.Plain);
  public static RichTextSettings Create(IRichTextSettings richText) => new(richText.ContentType, richText.MinimumLength, richText.MaximumLength);
  public static string Format(string contentType) => contentType.Trim().ToLowerInvariant();
}
