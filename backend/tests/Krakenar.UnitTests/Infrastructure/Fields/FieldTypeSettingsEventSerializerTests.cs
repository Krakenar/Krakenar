using FluentValidation;
using Krakenar.Contracts.Fields;
using Krakenar.Core;
using Krakenar.Core.Fields.Events;
using Krakenar.Core.Fields.Settings;
using Krakenar.Infrastructure.Events;
using MediaTypeNames = System.Net.Mime.MediaTypeNames;

namespace Krakenar.Infrastructure.Fields;

[Trait(Traits.Category, Categories.Unit)]
public class FieldTypeSettingsEventSerializerTests
{
  private readonly EventSerializer _serializer = new();

  [Fact(DisplayName = "BooleanSettings: it should round-trip an empty settings payload.")]
  public void Given_BooleanSettings_When_SerializeThenDeserialize_Then_Equal()
  {
    FieldTypeBooleanSettingsChanged source = new(new BooleanSettings());

    string json = _serializer.Serialize(source);
    FieldTypeBooleanSettingsChanged destination = Assert.IsType<FieldTypeBooleanSettingsChanged>(
      _serializer.Deserialize(typeof(FieldTypeBooleanSettingsChanged), json));

    Assert.Equal(source.Settings, destination.Settings);
    Assert.Equal(DataType.Boolean, destination.Settings.DataType);
    Assert.DoesNotContain(nameof(FieldTypeSettings.DataType), json, StringComparison.OrdinalIgnoreCase);
  }

  [Fact(DisplayName = "DateTimeSettings: it should serialize UTC bounds.")]
  public void Given_DateTimeSettings_When_Serialize_Then_JsonContainsBounds()
  {
    DateTime minimum = new(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc);
    DateTime maximum = new(2030, 12, 31, 23, 59, 59, DateTimeKind.Utc);
    FieldTypeDateTimeSettingsChanged source = new(new DateTimeSettings(minimum, maximum));

    string json = _serializer.Serialize(source);

    Assert.Contains("2020-01-01", json, StringComparison.Ordinal);
    Assert.Contains("2030-12-31", json, StringComparison.Ordinal);
  }

  [Fact(DisplayName = "DateTimeSettings: it should round-trip UTC bounds.")]
  public void Given_DateTimeSettings_When_SerializeThenDeserialize_Then_Equal()
  {
    DateTime minimum = new(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc);
    DateTime maximum = new(2030, 12, 31, 23, 59, 59, DateTimeKind.Utc);
    FieldTypeDateTimeSettingsChanged source = new(new DateTimeSettings(minimum, maximum));

    FieldTypeDateTimeSettingsChanged destination = RoundTrip(source);

    Assert.Equal(source.Settings, destination.Settings);
    Assert.Equal(DateTimeKind.Utc, destination.Settings.MinimumValue!.Value.Kind);
    Assert.Equal(DateTimeKind.Utc, destination.Settings.MaximumValue!.Value.Kind);
  }

  [Fact(DisplayName = "DateTimeSettings: it should round-trip when both bounds are absent.")]
  public void Given_EmptyDateTimeSettings_When_SerializeThenDeserialize_Then_NullBounds()
  {
    FieldTypeDateTimeSettingsChanged source = new(new DateTimeSettings());

    FieldTypeDateTimeSettingsChanged destination = RoundTrip(source);

    Assert.Null(destination.Settings.MinimumValue);
    Assert.Null(destination.Settings.MaximumValue);
  }

  [Fact(DisplayName = "DateTimeSettings: it should fail deserialization when minimum is after maximum.")]
  public void Given_InvertedDateTimeBoundsJson_When_Deserialize_Then_ValidationFails()
  {
    string json = """{"Settings":{"MinimumValue":"2030-01-01T00:00:00Z","MaximumValue":"2020-01-01T00:00:00Z"}}""";

    AssertValidationFailure(() => _serializer.Deserialize(typeof(FieldTypeDateTimeSettingsChanged), json));
  }

  [Fact(DisplayName = "NumberSettings: it should serialize minimum, maximum and step.")]
  public void Given_NumberSettings_When_Serialize_Then_JsonContainsProperties()
  {
    FieldTypeNumberSettingsChanged source = new(new NumberSettings(minimumValue: -1.5, maximumValue: 10, step: 0.25));

    string json = _serializer.Serialize(source);

    Assert.Contains("\"MinimumValue\":-1.5", json, StringComparison.Ordinal);
    Assert.Contains("\"MaximumValue\":10", json, StringComparison.Ordinal);
    Assert.Contains("\"Step\":0.25", json, StringComparison.Ordinal);
  }

  [Fact(DisplayName = "NumberSettings: it should round-trip minimum, maximum and step.")]
  public void Given_NumberSettings_When_SerializeThenDeserialize_Then_Equal()
  {
    FieldTypeNumberSettingsChanged source = new(new NumberSettings(minimumValue: -1.5, maximumValue: 10, step: 0.25));

    FieldTypeNumberSettingsChanged destination = RoundTrip(source);

    Assert.Equal(source.Settings, destination.Settings);
    Assert.Equal(DataType.Number, destination.Settings.DataType);
  }

  [Fact(DisplayName = "NumberSettings: it should round-trip when all properties are absent.")]
  public void Given_EmptyNumberSettings_When_SerializeThenDeserialize_Then_NullProperties()
  {
    FieldTypeNumberSettingsChanged source = new(new NumberSettings());

    FieldTypeNumberSettingsChanged destination = RoundTrip(source);

    Assert.Null(destination.Settings.MinimumValue);
    Assert.Null(destination.Settings.MaximumValue);
    Assert.Null(destination.Settings.Step);
  }

  [Fact(DisplayName = "NumberSettings: it should fail deserialization when minimum is greater than maximum.")]
  public void Given_InvertedNumberBoundsJson_When_Deserialize_Then_ValidationFails()
  {
    string json = """{"Settings":{"MinimumValue":10,"MaximumValue":1,"Step":null}}""";

    AssertValidationFailure(() => _serializer.Deserialize(typeof(FieldTypeNumberSettingsChanged), json));
  }

  [Fact(DisplayName = "RelatedContentSettings: it should serialize content type id and multiplicity.")]
  public void Given_RelatedContentSettings_When_Serialize_Then_JsonContainsProperties()
  {
    Guid contentTypeId = Guid.Parse("3f1c8a2e-6b4d-4e9a-9c7f-1a2b3c4d5e6f");
    FieldTypeRelatedContentSettingsChanged source = new(new RelatedContentSettings(contentTypeId, isMultiple: true));

    string json = _serializer.Serialize(source);

    Assert.Contains(contentTypeId.ToString(), json, StringComparison.OrdinalIgnoreCase);
    Assert.Contains("\"IsMultiple\":true", json, StringComparison.Ordinal);
  }

  [Fact(DisplayName = "RelatedContentSettings: it should round-trip content type id and multiplicity.")]
  public void Given_RelatedContentSettings_When_SerializeThenDeserialize_Then_Equal()
  {
    Guid contentTypeId = Guid.Parse("3f1c8a2e-6b4d-4e9a-9c7f-1a2b3c4d5e6f");
    FieldTypeRelatedContentSettingsChanged source = new(new RelatedContentSettings(contentTypeId, isMultiple: true));

    FieldTypeRelatedContentSettingsChanged destination = RoundTrip(source);

    Assert.Equal(source.Settings, destination.Settings);
    Assert.Equal(contentTypeId, destination.Settings.ContentTypeId);
    Assert.True(destination.Settings.IsMultiple);
  }

  [Fact(DisplayName = "RelatedContentSettings: it should round-trip the single-selection boundary.")]
  public void Given_RelatedContentSettingsSingle_When_SerializeThenDeserialize_Then_IsMultipleFalse()
  {
    FieldTypeRelatedContentSettingsChanged source = new(new RelatedContentSettings(Guid.Empty));

    FieldTypeRelatedContentSettingsChanged destination = RoundTrip(source);

    Assert.Equal(Guid.Empty, destination.Settings.ContentTypeId);
    Assert.False(destination.Settings.IsMultiple);
  }

  [Fact(DisplayName = "RichTextSettings: it should serialize content type and length bounds.")]
  public void Given_RichTextSettings_When_Serialize_Then_JsonContainsProperties()
  {
    FieldTypeRichTextSettingsChanged source = new(new RichTextSettings(MediaTypeNames.Text.Html, minimumLength: 1, maximumLength: 4000));

    string json = _serializer.Serialize(source);

    Assert.Contains("\"ContentType\":\"text/html\"", json, StringComparison.Ordinal);
    Assert.Contains("\"MinimumLength\":1", json, StringComparison.Ordinal);
    Assert.Contains("\"MaximumLength\":4000", json, StringComparison.Ordinal);
  }

  [Fact(DisplayName = "RichTextSettings: it should round-trip content type and length bounds.")]
  public void Given_RichTextSettings_When_SerializeThenDeserialize_Then_Equal()
  {
    FieldTypeRichTextSettingsChanged source = new(new RichTextSettings(MediaTypeNames.Text.Html, minimumLength: 1, maximumLength: 4000));

    FieldTypeRichTextSettingsChanged destination = RoundTrip(source);

    Assert.Equal(source.Settings, destination.Settings);
    Assert.Equal("text/html", destination.Settings.ContentType);
    Assert.Equal(1, destination.Settings.MinimumLength);
    Assert.Equal(4000, destination.Settings.MaximumLength);
  }

  [Fact(DisplayName = "RichTextSettings: it should deserialize an explicit plain-text payload.")]
  public void Given_PlainTextRichTextJson_When_Deserialize_Then_ValuesAreRestored()
  {
    string json = """{"Settings":{"ContentType":"text/plain","MinimumLength":2,"MaximumLength":8}}""";

    FieldTypeRichTextSettingsChanged destination = Assert.IsType<FieldTypeRichTextSettingsChanged>(
      _serializer.Deserialize(typeof(FieldTypeRichTextSettingsChanged), json));

    Assert.Equal("text/plain", destination.Settings.ContentType);
    Assert.Equal(2, destination.Settings.MinimumLength);
    Assert.Equal(8, destination.Settings.MaximumLength);
  }

  [Fact(DisplayName = "RichTextSettings: it should fail deserialization for an unsupported content type.")]
  public void Given_UnsupportedRichTextContentTypeJson_When_Deserialize_Then_ValidationFails()
  {
    string json = """{"Settings":{"ContentType":"application/json","MinimumLength":null,"MaximumLength":null}}""";

    AssertValidationFailure(() => _serializer.Deserialize(typeof(FieldTypeRichTextSettingsChanged), json));
  }

  [Fact(DisplayName = "SelectSettings: it should serialize options and multiplicity.")]
  public void Given_SelectSettings_When_Serialize_Then_JsonContainsOptions()
  {
    SelectSettings settings = new(
      [
        new SelectOption("Architecture", value: "arch", label: "Arch"),
        new SelectOption("Linux", isDisabled: true)
      ],
      isMultiple: true);
    FieldTypeSelectSettingsChanged source = new(settings);

    string json = _serializer.Serialize(source);

    Assert.Contains("\"Text\":\"Architecture\"", json, StringComparison.Ordinal);
    Assert.Contains("\"Value\":\"arch\"", json, StringComparison.Ordinal);
    Assert.Contains("\"IsMultiple\":true", json, StringComparison.Ordinal);
  }

  [Fact(DisplayName = "SelectSettings: it should round-trip options and multiplicity.")]
  public void Given_SelectSettings_When_SerializeThenDeserialize_Then_Equal()
  {
    SelectSettings settings = new(
      [
        new SelectOption("Architecture", value: "arch", label: "Arch"),
        new SelectOption("Linux", isDisabled: true)
      ],
      isMultiple: true);
    FieldTypeSelectSettingsChanged source = new(settings);

    FieldTypeSelectSettingsChanged destination = RoundTrip(source);

    Assert.Equal(source.Settings, destination.Settings);
    Assert.Equal(2, destination.Settings.Options.Count);
    Assert.True(destination.Settings.IsMultiple);
  }

  [Fact(DisplayName = "SelectSettings: it should deserialize an empty options collection with IsMultiple true.")]
  public void Given_EmptyMultipleSelectJson_When_Deserialize_Then_EmptyOptionsAndMultiple()
  {
    string json = """{"Settings":{"Options":[],"IsMultiple":true}}""";

    FieldTypeSelectSettingsChanged destination = Assert.IsType<FieldTypeSelectSettingsChanged>(
      _serializer.Deserialize(typeof(FieldTypeSelectSettingsChanged), json));

    Assert.Empty(destination.Settings.Options);
    Assert.True(destination.Settings.IsMultiple);
  }

  [Fact(DisplayName = "SelectSettings: it should fail deserialization when an option text is empty.")]
  public void Given_EmptySelectOptionTextJson_When_Deserialize_Then_ValidationFails()
  {
    string json = """{"Settings":{"Options":[{"Text":"   ","Value":null,"Label":null,"IsDisabled":false}],"IsMultiple":false}}""";

    AssertValidationFailure(() => _serializer.Deserialize(typeof(FieldTypeSelectSettingsChanged), json));
  }

  [Fact(DisplayName = "StringSettings: it should serialize lengths and pattern.")]
  public void Given_StringSettings_When_Serialize_Then_JsonContainsProperties()
  {
    FieldTypeStringSettingsChanged source = new(new StringSettings(minimumLength: 1, maximumLength: 64, pattern: "^[a-z]+$"));

    string json = _serializer.Serialize(source);
    JsonElement settings = JsonDocument.Parse(json).RootElement.GetProperty("Settings");

    Assert.Equal(1, settings.GetProperty("MinimumLength").GetInt32());
    Assert.Equal(64, settings.GetProperty("MaximumLength").GetInt32());
    Assert.Equal("^[a-z]+$", settings.GetProperty("Pattern").GetString());
  }

  [Fact(DisplayName = "StringSettings: it should round-trip lengths and pattern.")]
  public void Given_StringSettings_When_SerializeThenDeserialize_Then_Equal()
  {
    FieldTypeStringSettingsChanged source = new(new StringSettings(minimumLength: 1, maximumLength: 64, pattern: "^[a-z]+$"));

    FieldTypeStringSettingsChanged destination = RoundTrip(source);

    Assert.Equal(source.Settings, destination.Settings);
    Assert.Equal("^[a-z]+$", destination.Settings.Pattern);
  }

  [Fact(DisplayName = "StringSettings: it should round-trip when all properties are absent.")]
  public void Given_EmptyStringSettings_When_SerializeThenDeserialize_Then_NullProperties()
  {
    FieldTypeStringSettingsChanged source = new(new StringSettings());

    FieldTypeStringSettingsChanged destination = RoundTrip(source);

    Assert.Null(destination.Settings.MinimumLength);
    Assert.Null(destination.Settings.MaximumLength);
    Assert.Null(destination.Settings.Pattern);
  }

  [Fact(DisplayName = "StringSettings: it should fail deserialization when minimum length is zero.")]
  public void Given_ZeroMinimumLengthJson_When_Deserialize_Then_ValidationFails()
  {
    string json = """{"Settings":{"MinimumLength":0,"MaximumLength":null,"Pattern":null}}""";

    AssertValidationFailure(() => _serializer.Deserialize(typeof(FieldTypeStringSettingsChanged), json));
  }

  [Fact(DisplayName = "TagsSettings: it should round-trip an empty settings payload.")]
  public void Given_TagsSettings_When_SerializeThenDeserialize_Then_Equal()
  {
    FieldTypeTagsSettingsChanged source = new(new TagsSettings());

    string json = _serializer.Serialize(source);
    FieldTypeTagsSettingsChanged destination = Assert.IsType<FieldTypeTagsSettingsChanged>(
      _serializer.Deserialize(typeof(FieldTypeTagsSettingsChanged), json));

    Assert.Equal(source.Settings, destination.Settings);
    Assert.Equal(DataType.Tags, destination.Settings.DataType);
    Assert.DoesNotContain(nameof(FieldTypeSettings.DataType), json, StringComparison.OrdinalIgnoreCase);
  }

  private T RoundTrip<T>(T source) where T : DomainEvent
  {
    string json = _serializer.Serialize(source);
    return Assert.IsType<T>(_serializer.Deserialize(typeof(T), json));
  }

  private static void AssertValidationFailure(Action act)
  {
    Exception exception = Record.Exception(act);
    Assert.NotNull(exception);

    if (exception is ValidationException)
    {
      return;
    }

    Assert.Contains(Flatten(exception), e => e is ValidationException);
  }

  private static IEnumerable<Exception> Flatten(Exception exception)
  {
    Exception? current = exception;
    while (current is not null)
    {
      yield return current;
      current = current.InnerException;
    }
  }
}
