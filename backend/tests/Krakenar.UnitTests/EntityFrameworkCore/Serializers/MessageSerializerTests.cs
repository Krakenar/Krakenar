using Bogus;
using Krakenar.Core;
using Krakenar.Core.Messages;

namespace Krakenar.EntityFrameworkCore.Serializers;

[Trait(Traits.Category, Categories.Unit)]
public class MessageSerializerTests
{
  private static readonly Type SerializerType = InternalSerializer.GetType("MessageSerializer");
  private static readonly MethodInfo DeserializeResultDataMethod = InternalSerializer.GetMethod(SerializerType, "DeserializeResultData", typeof(string));
  private static readonly MethodInfo DeserializeVariablesMethod = InternalSerializer.GetMethod(SerializerType, "DeserializeVariables", typeof(string));
  private static readonly MethodInfo SerializeResultDataMethod = InternalSerializer.GetMethod(
    SerializerType, "SerializeResultData", typeof(IReadOnlyDictionary<string, string>));
  private static readonly MethodInfo SerializeVariablesMethod = InternalSerializer.GetMethod(
    SerializerType, "SerializeVariables", typeof(IReadOnlyDictionary<Identifier, VariableValue>));

  private readonly Faker _faker = new();

  [Fact(DisplayName = "DeserializeVariables: it should return an empty dictionary when the value is null.")]
  public void Given_Null_When_DeserializeVariables_Then_Empty()
  {
    Assert.Empty(DeserializeVariables(null));
  }

  [Fact(DisplayName = "DeserializeVariables: it should return an empty dictionary for an empty JSON object.")]
  public void Given_EmptyJsonObject_When_DeserializeVariables_Then_Empty()
  {
    Assert.Empty(DeserializeVariables("{}"));
  }

  [Fact(DisplayName = "DeserializeVariables: it should deserialize a dictionary of string to string.")]
  public void Given_Json_When_DeserializeVariables_Then_Dictionary()
  {
    string key = Key();
    string value = _faker.Lorem.Sentence();
    string json = JsonSerializer.Serialize(new Dictionary<string, string> { [key] = value });

    Dictionary<string, string> variables = DeserializeVariables(json);

    Assert.Single(variables);
    Assert.Equal(value, variables[key]);
  }

  [Fact(DisplayName = "DeserializeVariables: it should throw JsonException when the JSON is invalid.")]
  public void Given_InvalidJson_When_DeserializeVariables_Then_JsonException()
  {
    Assert.ThrowsAny<JsonException>(() => InvokeDeserializeVariables("{"));
  }

  [Fact(DisplayName = "SerializeVariables: it should return null when the dictionary is empty.")]
  public void Given_Empty_When_SerializeVariables_Then_Null()
  {
    Assert.Null(SerializeVariables(new Dictionary<Identifier, VariableValue>()));
  }

  [Fact(DisplayName = "SerializeVariables: it should serialize VariableValue dictionaries as string to string JSON.")]
  public void Given_Variables_When_SerializeVariables_Then_StringJson()
  {
    string key = Key();
    string value = _faker.Internet.Email();
    Dictionary<Identifier, VariableValue> variables = new()
    {
      [new Identifier(key)] = new VariableValue(value)
    };

    string? json = SerializeVariables(variables);

    Assert.NotNull(json);
    Dictionary<string, string> deserialized = Assert.IsType<Dictionary<string, string>>(
      JsonSerializer.Deserialize<Dictionary<string, string>>(json));
    Assert.Equal(value, Assert.Single(deserialized).Value);
    Assert.Equal(key, Assert.Single(deserialized).Key);
  }

  [Fact(DisplayName = "SerializeVariables: it should round-trip multiple variables.")]
  public void Given_MultipleVariables_When_SerializeAndDeserializeVariables_Then_RoundTrip()
  {
    string firstKey = Key();
    string secondKey = Key();
    Dictionary<Identifier, VariableValue> variables = new()
    {
      [new Identifier(firstKey)] = new VariableValue(_faker.Person.FirstName),
      [new Identifier(secondKey)] = new VariableValue(_faker.Random.Int().ToString("D", CultureInfo.InvariantCulture))
    };

    Dictionary<string, string> deserialized = DeserializeVariables(SerializeVariables(variables));

    Assert.Equal(2, deserialized.Count);
    Assert.Equal(variables[new Identifier(firstKey)].Value, deserialized[firstKey]);
    Assert.Equal(variables[new Identifier(secondKey)].Value, deserialized[secondKey]);
  }

  [Fact(DisplayName = "SerializeVariables: it should persist the trimmed VariableValue string.")]
  public void Given_PaddedValue_When_SerializeVariables_Then_TrimmedValuePersisted()
  {
    string key = Key();
    Dictionary<Identifier, VariableValue> variables = new()
    {
      [new Identifier(key)] = new VariableValue("  Hello World  ")
    };

    Dictionary<string, string> deserialized = DeserializeVariables(SerializeVariables(variables));

    Assert.Equal("Hello World", Assert.Single(deserialized).Value);
  }

  [Fact(DisplayName = "DeserializeResultData: it should return an empty dictionary when the value is null.")]
  public void Given_Null_When_DeserializeResultData_Then_Empty()
  {
    Assert.Empty(DeserializeResultData(null));
  }

  [Fact(DisplayName = "DeserializeResultData: it should return an empty dictionary for an empty JSON object.")]
  public void Given_EmptyJsonObject_When_DeserializeResultData_Then_Empty()
  {
    Assert.Empty(DeserializeResultData("{}"));
  }

  [Fact(DisplayName = "DeserializeResultData: it should deserialize a dictionary of string to string.")]
  public void Given_Json_When_DeserializeResultData_Then_Dictionary()
  {
    string json = JsonSerializer.Serialize(new Dictionary<string, string> { ["id"] = "sg-1" });

    Dictionary<string, string> resultData = DeserializeResultData(json);

    Assert.Equal("sg-1", Assert.Single(resultData).Value);
    Assert.Equal("id", Assert.Single(resultData).Key);
  }

  [Fact(DisplayName = "DeserializeResultData: it should throw JsonException when the JSON is invalid.")]
  public void Given_InvalidJson_When_DeserializeResultData_Then_JsonException()
  {
    Assert.ThrowsAny<JsonException>(() => InvokeDeserializeResultData("{"));
  }

  [Fact(DisplayName = "SerializeResultData: it should return null when the dictionary is null.")]
  public void Given_Null_When_SerializeResultData_Then_Null()
  {
    Assert.Null(SerializeResultData(null));
  }

  [Fact(DisplayName = "SerializeResultData: it should return null when the dictionary is empty.")]
  public void Given_Empty_When_SerializeResultData_Then_Null()
  {
    Assert.Null(SerializeResultData(new Dictionary<string, string>()));
  }

  [Fact(DisplayName = "SerializeResultData: it should serialize result data as string to string JSON.")]
  public void Given_ResultData_When_SerializeResultData_Then_StringJson()
  {
    Dictionary<string, string> resultData = new() { ["id"] = "sg-1", ["provider"] = "sendgrid" };

    string? json = SerializeResultData(resultData);

    Assert.NotNull(json);
    Dictionary<string, string> deserialized = Assert.IsType<Dictionary<string, string>>(
      JsonSerializer.Deserialize<Dictionary<string, string>>(json));
    Assert.Equal(2, deserialized.Count);
    Assert.Equal("sg-1", deserialized["id"]);
    Assert.Equal("sendgrid", deserialized["provider"]);
  }

  [Fact(DisplayName = "SerializeResultData: it should round-trip multiple result data entries.")]
  public void Given_MultipleEntries_When_SerializeAndDeserializeResultData_Then_RoundTrip()
  {
    Dictionary<string, string> resultData = new()
    {
      ["id"] = _faker.Random.AlphaNumeric(8),
      ["status"] = "queued"
    };

    Dictionary<string, string> deserialized = DeserializeResultData(SerializeResultData(resultData));

    Assert.Equal(2, deserialized.Count);
    Assert.Equal(resultData["id"], deserialized["id"]);
    Assert.Equal(resultData["status"], deserialized["status"]);
  }

  [Fact(DisplayName = "SerializeResultData: it should preserve blank result data values.")]
  public void Given_BlankValue_When_SerializeResultData_Then_Preserved()
  {
    Dictionary<string, string> resultData = new() { ["note"] = "   " };

    Dictionary<string, string> deserialized = DeserializeResultData(SerializeResultData(resultData));

    Assert.Equal("   ", Assert.Single(deserialized).Value);
  }

  private string Key() => _faker.Random.String2(8, "abcdefghijklmnopqrstuvwxyz");

  private static Dictionary<string, string> DeserializeVariables(string? value)
  {
    return Assert.IsType<Dictionary<string, string>>(InvokeDeserializeVariables(value));
  }

  private static object? InvokeDeserializeVariables(string? value) => InternalSerializer.Invoke(DeserializeVariablesMethod, value);

  private static string? SerializeVariables(IReadOnlyDictionary<Identifier, VariableValue> variables)
  {
    return InternalSerializer.Invoke(SerializeVariablesMethod, variables) as string;
  }

  private static Dictionary<string, string> DeserializeResultData(string? value)
  {
    return Assert.IsType<Dictionary<string, string>>(InvokeDeserializeResultData(value));
  }

  private static object? InvokeDeserializeResultData(string? value) => InternalSerializer.Invoke(DeserializeResultDataMethod, value);

  private static string? SerializeResultData(IReadOnlyDictionary<string, string>? resultData)
  {
    return InternalSerializer.Invoke(SerializeResultDataMethod, resultData) as string;
  }
}
