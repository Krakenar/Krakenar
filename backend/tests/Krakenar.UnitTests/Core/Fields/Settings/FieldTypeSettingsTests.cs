using FluentValidation;
using Krakenar.Contracts.Fields;
using Logitar;

namespace Krakenar.Core.Fields.Settings;

[Trait(Traits.Category, Categories.Unit)]
public class FieldTypeSettingsTests
{
  [Fact(DisplayName = "BooleanSettings: it should set DataType to Boolean.")]
  public void Given_BooleanSettings_When_Constructed_Then_DataTypeIsBoolean()
  {
    BooleanSettings settings = new();

    Assert.Equal(DataType.Boolean, settings.DataType);
  }

  [Fact(DisplayName = "DateTimeSettings: it should accept equal minimum and maximum values.")]
  public void Given_EqualDateTimeBounds_When_Constructed_Then_Accepted()
  {
    DateTime value = new(2026, 12, 17, 12, 0, 0, DateTimeKind.Utc);

    DateTimeSettings settings = new(value, value);

    Assert.Equal(DataType.DateTime, settings.DataType);
    Assert.Equal(value, settings.MinimumValue);
    Assert.Equal(value, settings.MaximumValue);
  }

  [Theory(DisplayName = "DateTimeSettings: it should convert bounds to UTC.")]
  [InlineData(DateTimeKind.Utc)]
  [InlineData(DateTimeKind.Local)]
  [InlineData(DateTimeKind.Unspecified)]
  public void Given_DateTimeBoundKind_When_Constructed_Then_BoundsUtc(DateTimeKind kind)
  {
    DateTime minimum = DateTime.SpecifyKind(new DateTime(2026, 1, 1, 0, 0, 0), kind);
    DateTime maximum = DateTime.SpecifyKind(new DateTime(2026, 12, 31, 0, 0, 0), kind);

    DateTimeSettings settings = new(minimum, maximum);

    Assert.Equal(minimum.AsUniversalTime(), settings.MinimumValue);
    Assert.Equal(maximum.AsUniversalTime(), settings.MaximumValue);
    Assert.Equal(DateTimeKind.Utc, settings.MinimumValue?.Kind);
    Assert.Equal(DateTimeKind.Utc, settings.MaximumValue?.Kind);
  }

  [Fact(DisplayName = "DateTimeSettings: it should throw ValidationException when minimum is after maximum.")]
  public void Given_InvertedDateTimeBounds_When_Constructed_Then_ValidationException()
  {
    DateTime minimum = new(2026, 12, 18, 0, 0, 0, DateTimeKind.Utc);
    DateTime maximum = new(2026, 12, 17, 0, 0, 0, DateTimeKind.Utc);

    Assert.Throws<ValidationException>(() => new DateTimeSettings(minimum, maximum));
  }

  [Fact(DisplayName = "NumberSettings: it should throw ValidationException when step is not positive or not less than maximum.")]
  public void Given_InvalidNumberStep_When_Constructed_Then_ValidationException()
  {
    Assert.Throws<ValidationException>(() => new NumberSettings(null, null, 0));
    Assert.Throws<ValidationException>(() => new NumberSettings(null, 5, 5));
    Assert.Throws<ValidationException>(() => new NumberSettings(10, 1, null));
  }

  [Fact(DisplayName = "NumberSettings: it should accept a positive step below the maximum.")]
  public void Given_ValidNumberSettings_When_Constructed_Then_Accepted()
  {
    NumberSettings settings = new(0, 10, 0.5);

    Assert.Equal(DataType.Number, settings.DataType);
    Assert.Equal(0, settings.MinimumValue);
    Assert.Equal(10, settings.MaximumValue);
    Assert.Equal(0.5, settings.Step);
  }

  [Fact(DisplayName = "RelatedContentSettings: it should keep the content type identifier and multiplicity.")]
  public void Given_RelatedContentSettings_When_Constructed_Then_ValuesAreKept()
  {
    Guid contentTypeId = Guid.NewGuid();

    RelatedContentSettings settings = new(contentTypeId, isMultiple: true);

    Assert.Equal(DataType.RelatedContent, settings.DataType);
    Assert.Equal(contentTypeId, settings.ContentTypeId);
    Assert.True(settings.IsMultiple);
  }

  [Fact(DisplayName = "RichTextSettings: it should normalize the content type and default to plain text.")]
  public void Given_RichTextContentType_When_Constructed_Then_Normalized()
  {
    RichTextSettings defaults = RichTextSettings.Create();
    RichTextSettings html = new("  TEXT/HTML  ", minimumLength: 1, maximumLength: 10);

    Assert.Equal(DataType.RichText, defaults.DataType);
    Assert.Equal("text/plain", defaults.ContentType);
    Assert.Equal("text/html", html.ContentType);
    Assert.Equal(1, html.MinimumLength);
    Assert.Equal(10, html.MaximumLength);
  }

  [Fact(DisplayName = "RichTextSettings: it should throw ValidationException for an unsupported content type or inverted lengths.")]
  public void Given_InvalidRichTextSettings_When_Constructed_Then_ValidationException()
  {
    Assert.Throws<ValidationException>(() => new RichTextSettings("application/json"));
    Assert.Throws<ValidationException>(() => new RichTextSettings("text/plain", minimumLength: 0));
    Assert.Throws<ValidationException>(() => new RichTextSettings("text/plain", minimumLength: 5, maximumLength: 4));
  }

  [Fact(DisplayName = "SelectOption: it should trim text and clean optional value and label.")]
  public void Given_SelectOption_When_Constructed_Then_Trimmed()
  {
    SelectOption option = new("  Architecture  ", "  arch  ", "   ", isDisabled: true);

    Assert.Equal("Architecture", option.Text);
    Assert.Equal("arch", option.Value);
    Assert.Null(option.Label);
    Assert.True(option.IsDisabled);
  }

  [Fact(DisplayName = "SelectOption: it should throw ValidationException when text is empty.")]
  public void Given_EmptySelectOptionText_When_Constructed_Then_ValidationException()
  {
    ValidationException exception = Assert.Throws<ValidationException>(() => new SelectOption("   "));

    Assert.Contains(exception.Errors, e => e.PropertyName == nameof(SelectOption.Text) && e.ErrorCode == "NotEmptyValidator");
  }

  [Fact(DisplayName = "SelectSettings: it should compare options by value.")]
  public void Given_EquivalentSelectSettings_When_Compared_Then_Equal()
  {
    SelectSettings left = new([new SelectOption("Linux"), new SelectOption("Architecture", value: "arch")], isMultiple: true);
    SelectSettings right = new([new SelectOption("Linux"), new SelectOption("Architecture", value: "arch")], isMultiple: true);

    Assert.Equal(DataType.Select, left.DataType);
    Assert.Equal(left, right);
    Assert.Equal(left.GetHashCode(), right.GetHashCode());
  }

  [Fact(DisplayName = "StringSettings: it should clean the pattern and reject inverted lengths.")]
  public void Given_StringSettings_When_Constructed_Then_PatternCleaned()
  {
    StringSettings settings = new(1, 32, "  ^[a-z]+$  ");

    Assert.Equal(DataType.String, settings.DataType);
    Assert.Equal("^[a-z]+$", settings.Pattern);

    StringSettings emptyPattern = new(null, null, "   ");
    Assert.Null(emptyPattern.Pattern);

    Assert.Throws<ValidationException>(() => new StringSettings(0, null, null));
    Assert.Throws<ValidationException>(() => new StringSettings(4, 3, null));
  }

  [Fact(DisplayName = "TagsSettings: it should set DataType to Tags.")]
  public void Given_TagsSettings_When_Constructed_Then_DataTypeIsTags()
  {
    TagsSettings settings = new();

    Assert.Equal(DataType.Tags, settings.DataType);
  }
}
