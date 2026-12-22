using System.Reflection;
using Bogus;
using Krakenar.Core;
using Krakenar.Core.Messages;

namespace Krakenar.EntityFrameworkCore.Serializers;

[Trait(Traits.Category, Categories.Unit)]
public class VariablesSerializerTests
{
  private static readonly Type SerializerType = InternalSerializer.GetType("VariablesSerializer");
  private static readonly MethodInfo DeserializeMethod = InternalSerializer.GetMethod(SerializerType, "Deserialize", typeof(string));
  private static readonly MethodInfo SerializeMethod = InternalSerializer.GetMethod(
    SerializerType, "Serialize", typeof(IReadOnlyDictionary<Identifier, VariableValue>));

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

    Dictionary<string, string> variables = Deserialize(json);

    Assert.Single(variables);
    Assert.Equal(value, variables[key]);
  }

  [Fact(DisplayName = "Deserialize: it should throw JsonException when the JSON is invalid.")]
  public void Given_InvalidJson_When_Deserialize_Then_JsonException()
  {
    Assert.ThrowsAny<JsonException>(() => InvokeDeserialize("{"));
  }

  [Fact(DisplayName = "Serialize: it should return null when the dictionary is empty.")]
  public void Given_Empty_When_Serialize_Then_Null()
  {
    Assert.Null(Serialize(new Dictionary<Identifier, VariableValue>()));
  }

  [Fact(DisplayName = "Serialize: it should serialize VariableValue dictionaries as string to string JSON.")]
  public void Given_Variables_When_Serialize_Then_StringJson()
  {
    string key = Key();
    string value = _faker.Internet.Email();
    Dictionary<Identifier, VariableValue> variables = new()
    {
      [new Identifier(key)] = new VariableValue(value)
    };

    string? json = Serialize(variables);

    Assert.NotNull(json);
    Dictionary<string, string> deserialized = Assert.IsType<Dictionary<string, string>>(
      JsonSerializer.Deserialize<Dictionary<string, string>>(json));
    Assert.Equal(value, Assert.Single(deserialized).Value);
    Assert.Equal(key, Assert.Single(deserialized).Key);
  }

  [Fact(DisplayName = "Serialize: it should round-trip multiple variables.")]
  public void Given_MultipleVariables_When_SerializeAndDeserialize_Then_RoundTrip()
  {
    string firstKey = Key();
    string secondKey = Key();
    Dictionary<Identifier, VariableValue> variables = new()
    {
      [new Identifier(firstKey)] = new VariableValue(_faker.Person.FirstName),
      [new Identifier(secondKey)] = new VariableValue(_faker.Random.Int().ToString())
    };

    Dictionary<string, string> deserialized = Deserialize(Serialize(variables));

    Assert.Equal(2, deserialized.Count);
    Assert.Equal(variables[new Identifier(firstKey)].Value, deserialized[firstKey]);
    Assert.Equal(variables[new Identifier(secondKey)].Value, deserialized[secondKey]);
  }

  [Fact(DisplayName = "Serialize: it should persist the trimmed VariableValue string.")]
  public void Given_PaddedValue_When_Serialize_Then_TrimmedValuePersisted()
  {
    string key = Key();
    Dictionary<Identifier, VariableValue> variables = new()
    {
      [new Identifier(key)] = new VariableValue("  Hello World  ")
    };

    Dictionary<string, string> deserialized = Deserialize(Serialize(variables));

    Assert.Equal("Hello World", Assert.Single(deserialized).Value);
  }

  private string Key() => _faker.Random.String2(8, "abcdefghijklmnopqrstuvwxyz");

  private static Dictionary<string, string> Deserialize(string? value)
  {
    return Assert.IsType<Dictionary<string, string>>(InvokeDeserialize(value));
  }

  private static object? InvokeDeserialize(string? value) => InternalSerializer.Invoke(DeserializeMethod, value);

  private static string? Serialize(IReadOnlyDictionary<Identifier, VariableValue> variables)
  {
    return InternalSerializer.Invoke(SerializeMethod, variables) as string;
  }
}
