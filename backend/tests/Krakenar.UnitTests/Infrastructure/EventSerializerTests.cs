using Krakenar.Core;
using Krakenar.Core.Contents;
using Krakenar.Core.Contents.Events;
using Krakenar.Core.Fields;
using Krakenar.Core.Localization;
using Krakenar.Core.Localization.Events;
using Krakenar.Core.Users.Events;
using Krakenar.Infrastructure.Events;

namespace Krakenar.Infrastructure;

[Trait(Traits.Category, Categories.Unit)]
public class EventSerializerTests
{
  private readonly EventSerializer _serializer = new();

  [Fact(DisplayName = "It should serialize and deserialize ContentLocale field values keyed by Guid.")]
  public void It_should_serialize_and_deserialize_ContentLocale_field_values_keyed_by_Guid()
  {
    Guid fieldId = Guid.NewGuid();
    ContentLocale invariant = new(
      TestValues.UniqueName("Home"),
      fieldValues: new Dictionary<Guid, FieldValue> { [fieldId] = new("Hello World") }.AsReadOnly());
    ContentCreated source = new(ContentTypeId.NewId(null), invariant);

    string json = _serializer.Serialize(source);
    ContentCreated destination = Assert.IsType<ContentCreated>(_serializer.Deserialize(typeof(ContentCreated), json));

    Assert.Equal(source.Invariant, destination.Invariant);
    Assert.Equal("Hello World", Assert.Single(destination.Invariant.FieldValues).Value.Value);
    Assert.Equal(fieldId, Assert.Single(destination.Invariant.FieldValues).Key);
  }

  [Fact(DisplayName = "It should serialize FieldValue dictionary values as scalars in ContentLocaleChanged.")]
  public void It_should_serialize_FieldValue_dictionary_values_as_scalars()
  {
    Guid fieldId = Guid.NewGuid();
    ContentLocale locale = new(
      TestValues.UniqueName("Home"),
      fieldValues: new Dictionary<Guid, FieldValue> { [fieldId] = new("Hello World") }.AsReadOnly());
    ContentLocaleChanged source = new(LanguageId: null, locale);

    string json = _serializer.Serialize(source);

    Assert.Contains($"\"{fieldId}\"", json);
    Assert.Contains("Hello World", json);

    ContentLocaleChanged destination = Assert.IsType<ContentLocaleChanged>(
      _serializer.Deserialize(typeof(ContentLocaleChanged), json));

    Assert.Equal(locale, destination.Locale);
  }

  [Fact(DisplayName = "It should serialize and deserialize dictionaries keyed by Identifier.")]
  public void It_should_serialize_and_deserialize_dictionaries_keyed_by_Identifier()
  {
    Dictionary<Identifier, CustomAttributeValue> customAttributes = new()
    {
      [new Identifier("department")] = new CustomAttributeValue("Engineering"),
      [new Identifier("level")] = new CustomAttributeValue("Senior")
    };
    UserUpdated source = new(null, null, null, null, null, null, null, null, null, null, null, customAttributes);

    string json = _serializer.Serialize(source);
    UserUpdated destination = Assert.IsType<UserUpdated>(_serializer.Deserialize(typeof(UserUpdated), json));

    Assert.NotNull(destination.CustomAttributes);
    Assert.Equal(2, destination.CustomAttributes.Count);
    Assert.Equal("Engineering", destination.CustomAttributes[new Identifier("department")].Value);
    Assert.Equal("Senior", destination.CustomAttributes[new Identifier("level")].Value);
  }

  [Fact(DisplayName = "It should serialize TranslationValue dictionary values as scalars.")]
  public void It_should_serialize_TranslationValue_dictionary_values_as_scalars()
  {
    Dictionary<Identifier, TranslationValue?> translations = new()
    {
      [new Identifier("hello")] = new TranslationValue("Bonjour"),
      [new Identifier("bye")] = null
    };
    LanguageTranslationsUpdated source = new(translations);

    string json = _serializer.Serialize(source);
    Assert.Contains("\"hello\":\"Bonjour\"", json);
    Assert.Contains("\"bye\":null", json);

    LanguageTranslationsUpdated destination = Assert.IsType<LanguageTranslationsUpdated>(
      _serializer.Deserialize(typeof(LanguageTranslationsUpdated), json));

    Assert.Equal(2, destination.Translations.Count);
    Assert.Equal("Bonjour", destination.Translations[new Identifier("hello")]!.Value);
    Assert.Null(destination.Translations[new Identifier("bye")]);
  }

  [Fact(DisplayName = "Deserialize: it should throw ArgumentException when JSON is not a DomainEvent.")]
  public void Given_NonEventJson_When_Deserialize_Then_ArgumentException()
  {
    ArgumentException exception = Assert.Throws<ArgumentException>(
      () => _serializer.Deserialize(typeof(LanguageTranslationsUpdated), "null"));

    Assert.Equal("json", exception.ParamName);
    Assert.Contains(nameof(LanguageTranslationsUpdated), exception.Message);
  }
}
