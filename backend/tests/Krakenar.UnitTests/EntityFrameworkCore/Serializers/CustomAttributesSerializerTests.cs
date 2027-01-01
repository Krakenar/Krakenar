using Bogus;
using Krakenar.Core;

namespace Krakenar.EntityFrameworkCore.Serializers;

[Trait(Traits.Category, Categories.Unit)]
public class CustomAttributesSerializerTests
{
  private static readonly Type SerializerType = InternalSerializer.GetType("CustomAttributesSerializer");
  private static readonly MethodInfo DeserializeMethod = InternalSerializer.GetMethod(SerializerType, "Deserialize", typeof(string));
  private static readonly MethodInfo SerializeIdentifiersMethod = InternalSerializer.GetMethod(
    SerializerType, "Serialize", typeof(IReadOnlyDictionary<Identifier, CustomAttributeValue>));
  private static readonly MethodInfo SerializeStringsMethod = InternalSerializer.GetMethod(
    SerializerType, "Serialize", typeof(IReadOnlyDictionary<string, string>));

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

    Dictionary<string, string> customAttributes = Deserialize(json);

    Assert.Single(customAttributes);
    Assert.Equal(value, customAttributes[key]);
  }

  [Fact(DisplayName = "Deserialize: it should throw JsonException when the JSON is invalid.")]
  public void Given_InvalidJson_When_Deserialize_Then_JsonException()
  {
    Assert.ThrowsAny<JsonException>(() => InvokeDeserialize("{"));
  }

  [Fact(DisplayName = "Serialize: it should return null when an Identifier dictionary is empty.")]
  public void Given_EmptyIdentifiers_When_Serialize_Then_Null()
  {
    Assert.Null(Serialize(new Dictionary<Identifier, CustomAttributeValue>()));
  }

  [Fact(DisplayName = "Serialize: it should return null when a string dictionary is empty.")]
  public void Given_EmptyStrings_When_Serialize_Then_Null()
  {
    Assert.Null(Serialize(new Dictionary<string, string>()));
  }

  [Fact(DisplayName = "Serialize: it should serialize Identifier custom attributes as string to string JSON.")]
  public void Given_IdentifierCustomAttributes_When_Serialize_Then_StringJson()
  {
    string key = Key();
    string value = _faker.Commerce.Department();
    Dictionary<Identifier, CustomAttributeValue> customAttributes = new()
    {
      [new Identifier(key)] = new CustomAttributeValue(value)
    };

    string? json = Serialize(customAttributes);

    Assert.NotNull(json);
    Dictionary<string, string> deserialized = Assert.IsType<Dictionary<string, string>>(
      JsonSerializer.Deserialize<Dictionary<string, string>>(json));
    Assert.Equal(value, Assert.Single(deserialized).Value);
    Assert.Equal(key, Assert.Single(deserialized).Key);
  }

  [Fact(DisplayName = "Serialize: it should serialize string custom attributes as JSON.")]
  public void Given_StringCustomAttributes_When_Serialize_Then_Json()
  {
    string key = Key();
    string value = _faker.Random.Word();
    Dictionary<string, string> customAttributes = new() { [key] = value };

    string? json = Serialize(customAttributes);

    Assert.NotNull(json);
    Assert.Equal(value, Assert.Single(Deserialize(json)).Value);
  }

  [Fact(DisplayName = "Serialize: it should round-trip multiple Identifier custom attributes.")]
  public void Given_MultipleIdentifiers_When_SerializeAndDeserialize_Then_RoundTrip()
  {
    string firstKey = Key();
    string secondKey = Key();
    Dictionary<Identifier, CustomAttributeValue> customAttributes = new()
    {
      [new Identifier(firstKey)] = new CustomAttributeValue(_faker.Lorem.Word()),
      [new Identifier(secondKey)] = new CustomAttributeValue(_faker.Random.Int().ToString("D", CultureInfo.InvariantCulture))
    };

    Dictionary<string, string> deserialized = Deserialize(Serialize(customAttributes));

    Assert.Equal(2, deserialized.Count);
    Assert.Equal(customAttributes[new Identifier(firstKey)].Value, deserialized[firstKey]);
    Assert.Equal(customAttributes[new Identifier(secondKey)].Value, deserialized[secondKey]);
  }

  [Fact(DisplayName = "Serialize: it should persist the trimmed custom attribute value.")]
  public void Given_PaddedValue_When_Serialize_Then_TrimmedValuePersisted()
  {
    string key = Key();
    Dictionary<Identifier, CustomAttributeValue> customAttributes = new()
    {
      [new Identifier(key)] = new CustomAttributeValue("  Engineering  ")
    };

    Dictionary<string, string> deserialized = Deserialize(Serialize(customAttributes));

    Assert.Equal("Engineering", Assert.Single(deserialized).Value);
  }

  private string Key() => _faker.Random.String2(8, "abcdefghijklmnopqrstuvwxyz");

  private static Dictionary<string, string> Deserialize(string? value)
  {
    return Assert.IsType<Dictionary<string, string>>(InvokeDeserialize(value));
  }

  private static object? InvokeDeserialize(string? value) => InternalSerializer.Invoke(DeserializeMethod, value);

  private static string? Serialize(IReadOnlyDictionary<Identifier, CustomAttributeValue> customAttributes)
  {
    return InternalSerializer.Invoke(SerializeIdentifiersMethod, customAttributes) as string;
  }

  private static string? Serialize(IReadOnlyDictionary<string, string> customAttributes)
  {
    return InternalSerializer.Invoke(SerializeStringsMethod, customAttributes) as string;
  }
}
