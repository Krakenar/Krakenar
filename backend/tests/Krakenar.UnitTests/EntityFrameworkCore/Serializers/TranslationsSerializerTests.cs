using System.Reflection;
using Bogus;

namespace Krakenar.EntityFrameworkCore.Serializers;

[Trait(Traits.Category, Categories.Unit)]
public class TranslationsSerializerTests
{
  private static readonly Type SerializerType = InternalSerializer.GetType("TranslationsSerializer");
  private static readonly MethodInfo DeserializeMethod = InternalSerializer.GetMethod(SerializerType, "Deserialize", typeof(string));
  private static readonly MethodInfo SerializeMethod = InternalSerializer.GetMethod(SerializerType, "Serialize", typeof(IDictionary<string, string>));

  private readonly Faker _faker = new();

  [Fact(DisplayName = "Deserialize: it should return an empty dictionary when the value is null.")]
  public void Given_Null_When_Deserialize_Then_Empty()
  {
    Assert.Empty(Deserialize(null));
  }

  [Fact(DisplayName = "Deserialize: it should return an empty dictionary for an empty JSON object.")]
  public void Given_EmptyJsonObject_When_Deserialize_Then_Empty()
  {
    Assert.Empty(Deserialize("{}"));
  }

  [Fact(DisplayName = "Deserialize: it should deserialize a dictionary of string to string.")]
  public void Given_Json_When_Deserialize_Then_Dictionary()
  {
    string key = Key();
    string value = _faker.Lorem.Sentence();
    string json = JsonSerializer.Serialize(new Dictionary<string, string> { [key] = value });

    Dictionary<string, string> translations = Deserialize(json);

    Assert.Single(translations);
    Assert.Equal(value, translations[key]);
  }

  [Fact(DisplayName = "Deserialize: it should throw JsonException when the JSON is invalid.")]
  public void Given_InvalidJson_When_Deserialize_Then_JsonException()
  {
    Assert.ThrowsAny<JsonException>(() => InvokeDeserialize("{"));
  }

  [Fact(DisplayName = "Serialize: it should return null when the dictionary is empty.")]
  public void Given_Empty_When_Serialize_Then_Null()
  {
    Assert.Null(Serialize(new Dictionary<string, string>()));
  }

  [Fact(DisplayName = "Serialize: it should serialize translations as string to string JSON.")]
  public void Given_Translations_When_Serialize_Then_Json()
  {
    string key = Key();
    string value = _faker.Lorem.Word();
    Dictionary<string, string> translations = new() { [key] = value };

    string? json = Serialize(translations);

    Assert.NotNull(json);
    Dictionary<string, string> deserialized = Assert.IsType<Dictionary<string, string>>(
      JsonSerializer.Deserialize<Dictionary<string, string>>(json));
    Assert.Equal(value, Assert.Single(deserialized).Value);
    Assert.Equal(key, Assert.Single(deserialized).Key);
  }

  [Fact(DisplayName = "Serialize: it should round-trip multiple translations.")]
  public void Given_MultipleTranslations_When_SerializeAndDeserialize_Then_RoundTrip()
  {
    string firstKey = Key();
    string secondKey = Key();
    Dictionary<string, string> translations = new()
    {
      [firstKey] = _faker.Lorem.Word(),
      [secondKey] = _faker.Lorem.Sentence()
    };

    Dictionary<string, string> deserialized = Deserialize(Serialize(translations));

    Assert.Equal(2, deserialized.Count);
    Assert.Equal(translations[firstKey], deserialized[firstKey]);
    Assert.Equal(translations[secondKey], deserialized[secondKey]);
  }

  [Fact(DisplayName = "Serialize: it should preserve blank translation values.")]
  public void Given_BlankValue_When_Serialize_Then_Preserved()
  {
    string key = Key();
    Dictionary<string, string> translations = new() { [key] = "   " };

    Dictionary<string, string> deserialized = Deserialize(Serialize(translations));

    Assert.Equal("   ", Assert.Single(deserialized).Value);
  }

  private string Key() => _faker.Random.String2(8, "abcdefghijklmnopqrstuvwxyz");

  private static Dictionary<string, string> Deserialize(string? value)
  {
    return Assert.IsType<Dictionary<string, string>>(InvokeDeserialize(value));
  }

  private static object? InvokeDeserialize(string? value) => InternalSerializer.Invoke(DeserializeMethod, value);

  private static string? Serialize(IDictionary<string, string> translations)
  {
    return InternalSerializer.Invoke(SerializeMethod, translations) as string;
  }
}
