using FluentValidation;
using Krakenar.Core;
using Krakenar.Core.Settings;
using Krakenar.Infrastructure.Converters;

namespace Krakenar.Infrastructure.Converters;

[Trait(Traits.Category, Categories.Unit)]
public class UniqueNameConverterTests
{
  private readonly JsonSerializerOptions _options = new()
  {
    Converters = { new UniqueNameConverter() }
  };

  [Fact(DisplayName = "Read/Write: it should round-trip a UniqueName as a JSON string.")]
  public void Given_UniqueName_When_SerializeThenDeserialize_Then_Equal()
  {
    UniqueName source = new(new UniqueNameSettings(allowedCharacters: null), "  Admin  ");

    string json = JsonSerializer.Serialize(source, _options);
    UniqueName? destination = JsonSerializer.Deserialize<UniqueName>(json, _options);

    Assert.Equal("\"Admin\"", json);
    Assert.NotNull(destination);
    Assert.Equal("Admin", destination.Value);
  }

  [Theory(DisplayName = "Read: it should return null for null, empty, and whitespace values.")]
  [InlineData("null")]
  [InlineData("\"\"")]
  [InlineData("\"   \"")]
  public void Given_NullOrWhitespace_When_Deserialize_Then_Null(string json)
  {
    Assert.Null(JsonSerializer.Deserialize<UniqueName>(json, _options));
  }

  [Fact(DisplayName = "Read: it should throw ValidationException when the value exceeds MaximumLength.")]
  public void Given_ValueLongerThanMaximum_When_Deserialize_Then_ValidationException()
  {
    string value = new('a', UniqueName.MaximumLength + 1);

    ValidationException exception = Assert.Throws<ValidationException>(
      () => JsonSerializer.Deserialize<UniqueName>(JsonSerializer.Serialize(value), _options));

    Assert.Contains(exception.Errors, e => e.ErrorCode == "MaximumLengthValidator");
  }

  [Fact(DisplayName = "Read: it should accept a value at MaximumLength when allowed characters are unrestricted.")]
  public void Given_ValueAtMaximumLength_When_Deserialize_Then_UniqueNameCreated()
  {
    string value = new('a', UniqueName.MaximumLength);

    UniqueName? destination = JsonSerializer.Deserialize<UniqueName>(JsonSerializer.Serialize(value), _options);

    Assert.NotNull(destination);
    Assert.Equal(value, destination.Value);
  }
}
