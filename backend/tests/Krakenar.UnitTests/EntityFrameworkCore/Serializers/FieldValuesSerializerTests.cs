using Bogus;
using Krakenar.Core.Fields;

namespace Krakenar.EntityFrameworkCore.Serializers;

[Trait(Traits.Category, Categories.Unit)]
public class FieldValuesSerializerTests
{
  private static readonly Type SerializerType = InternalSerializer.GetType("FieldValuesSerializer");
  private static readonly MethodInfo DeserializeMethod = InternalSerializer.GetMethod(SerializerType, "Deserialize", typeof(string));
  private static readonly MethodInfo SerializeFieldValuesMethod = InternalSerializer.GetMethod(
    SerializerType, "Serialize", typeof(IReadOnlyDictionary<Guid, FieldValue>));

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

  [Fact(DisplayName = "Deserialize: it should deserialize a dictionary of Guid to string.")]
  public void Given_Json_When_Deserialize_Then_Dictionary()
  {
    Guid id = Guid.NewGuid();
    string value = _faker.Lorem.Sentence();
    string json = JsonSerializer.Serialize(new Dictionary<Guid, string> { [id] = value });

    Dictionary<Guid, string> fieldValues = Deserialize(json);

    Assert.Single(fieldValues);
    Assert.Equal(value, fieldValues[id]);
  }

  [Fact(DisplayName = "Deserialize: it should throw JsonException when the JSON is invalid.")]
  public void Given_InvalidJson_When_Deserialize_Then_JsonException()
  {
    Assert.ThrowsAny<JsonException>(() => InvokeDeserialize("{"));
  }

  [Fact(DisplayName = "Deserialize: it should throw JsonException when a key is not a Guid.")]
  public void Given_NonGuidKey_When_Deserialize_Then_JsonException()
  {
    Assert.ThrowsAny<JsonException>(() => InvokeDeserialize("""{"not-a-guid":"value"}"""));
  }

  [Fact(DisplayName = "Serialize: it should return null when the dictionary is empty.")]
  public void Given_Empty_When_Serialize_Then_Null()
  {
    Assert.Null(Serialize(new Dictionary<Guid, FieldValue>()));
  }

  [Fact(DisplayName = "Serialize: it should serialize FieldValue dictionaries as Guid to string JSON.")]
  public void Given_FieldValues_When_Serialize_Then_GuidStringJson()
  {
    Guid id = Guid.NewGuid();
    string value = _faker.Commerce.ProductName();
    Dictionary<Guid, FieldValue> fieldValues = new()
    {
      [id] = new FieldValue(value)
    };

    string? json = Serialize(fieldValues);

    Assert.NotNull(json);
    Dictionary<Guid, string> deserialized = Assert.IsType<Dictionary<Guid, string>>(
      JsonSerializer.Deserialize<Dictionary<Guid, string>>(json));
    Assert.Single(deserialized);
    Assert.Equal(value, deserialized[id]);
  }

  [Fact(DisplayName = "Serialize: it should round-trip multiple field values.")]
  public void Given_MultipleFieldValues_When_SerializeAndDeserialize_Then_RoundTrip()
  {
    Guid firstId = Guid.NewGuid();
    Guid secondId = Guid.NewGuid();
    Dictionary<Guid, FieldValue> fieldValues = new()
    {
      [firstId] = new FieldValue(_faker.Lorem.Word()),
      [secondId] = new FieldValue(_faker.Random.Int().ToString("D", CultureInfo.InvariantCulture))
    };

    Dictionary<Guid, string> deserialized = Deserialize(Serialize(fieldValues));

    Assert.Equal(2, deserialized.Count);
    Assert.Equal(fieldValues[firstId].Value, deserialized[firstId]);
    Assert.Equal(fieldValues[secondId].Value, deserialized[secondId]);
  }

  [Fact(DisplayName = "Serialize: it should persist the trimmed FieldValue string.")]
  public void Given_PaddedFieldValue_When_Serialize_Then_TrimmedValuePersisted()
  {
    Guid id = Guid.NewGuid();
    Dictionary<Guid, FieldValue> fieldValues = new()
    {
      [id] = new FieldValue("  Hello World  ")
    };

    Dictionary<Guid, string> deserialized = Deserialize(Serialize(fieldValues));

    Assert.Equal("Hello World", Assert.Single(deserialized).Value);
  }

  private static Dictionary<Guid, string> Deserialize(string? value)
  {
    return Assert.IsType<Dictionary<Guid, string>>(InvokeDeserialize(value));
  }

  private static object? InvokeDeserialize(string? value) => InternalSerializer.Invoke(DeserializeMethod, value);

  private static string? Serialize(IReadOnlyDictionary<Guid, FieldValue> fieldValues)
  {
    return InternalSerializer.Invoke(SerializeFieldValuesMethod, fieldValues) as string;
  }
}
