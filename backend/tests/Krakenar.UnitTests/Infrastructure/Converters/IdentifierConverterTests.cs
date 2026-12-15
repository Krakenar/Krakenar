using Krakenar.Core;
using Krakenar.Infrastructure.Converters;

namespace Krakenar.Infrastructure.Converters;

[Trait(Traits.Category, Categories.Unit)]
public class IdentifierConverterTests
{
  private readonly JsonSerializerOptions _options = new()
  {
    Converters = { new IdentifierConverter() }
  };

  [Fact(DisplayName = "Read/Write: it should round-trip an Identifier as a JSON string.")]
  public void Given_Identifier_When_SerializeThenDeserialize_Then_Equal()
  {
    Identifier source = new("department");

    string json = JsonSerializer.Serialize(source, _options);
    Identifier? destination = JsonSerializer.Deserialize<Identifier>(json, _options);

    Assert.Equal("\"department\"", json);
    Assert.Equal(source, destination);
  }

  [Theory(DisplayName = "Read: it should return null for null, empty, and whitespace values.")]
  [InlineData("null")]
  [InlineData("\"\"")]
  [InlineData("\"   \"")]
  public void Given_NullOrWhitespace_When_Deserialize_Then_Null(string json)
  {
    Assert.Null(JsonSerializer.Deserialize<Identifier>(json, _options));
  }

  [Fact(DisplayName = "ReadAsPropertyName: it should deserialize dictionary keys as Identifiers.")]
  public void Given_DictionaryKeyedByIdentifier_When_Deserialize_Then_KeysParsed()
  {
    Dictionary<Identifier, string> source = new()
    {
      [new Identifier("alpha")] = "A",
      [new Identifier("beta")] = "B"
    };

    string json = JsonSerializer.Serialize(source, _options);
    Dictionary<Identifier, string>? destination = JsonSerializer.Deserialize<Dictionary<Identifier, string>>(json, _options);

    Assert.NotNull(destination);
    Assert.Equal(2, destination.Count);
    Assert.Equal("A", destination[new Identifier("alpha")]);
    Assert.Equal("B", destination[new Identifier("beta")]);
  }

  [Fact(DisplayName = "ReadAsPropertyName: it should throw InvalidOperationException when the property name is empty.")]
  public void Given_EmptyPropertyName_When_DeserializeDictionary_Then_InvalidOperationException()
  {
    InvalidOperationException exception = Assert.Throws<InvalidOperationException>(
      () => JsonSerializer.Deserialize<Dictionary<Identifier, string>>("{\"\": \"value\"}", _options));

    Assert.Contains("identifier", exception.Message, StringComparison.OrdinalIgnoreCase);
  }
}
