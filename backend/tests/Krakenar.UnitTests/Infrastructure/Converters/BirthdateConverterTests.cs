using FluentValidation;
using Krakenar.Core.Users;
using Krakenar.Infrastructure.Converters;

namespace Krakenar.Infrastructure.Converters;

[Trait(Traits.Category, Categories.Unit)]
public class BirthdateConverterTests
{
  private readonly JsonSerializerOptions _options = new()
  {
    Converters = { new BirthdateConverter() }
  };

  [Fact(DisplayName = "Read/Write: it should round-trip a past birthdate.")]
  public void Given_PastBirthdate_When_SerializeThenDeserialize_Then_Equal()
  {
    Birthdate source = new(new DateTime(1990, 5, 17, 0, 0, 0, DateTimeKind.Utc));

    string json = JsonSerializer.Serialize(source, _options);
    Birthdate? destination = JsonSerializer.Deserialize<Birthdate>(json, _options);

    Assert.NotNull(destination);
    Assert.Equal(source.Value, destination.Value);
  }

  [Fact(DisplayName = "Read: it should return null when the JSON token is not a DateTime.")]
  public void Given_NonDateTimeToken_When_Deserialize_Then_Null()
  {
    Assert.Null(JsonSerializer.Deserialize<Birthdate>("\"not-a-date\"", _options));
  }

  [Fact(DisplayName = "Read: it should throw ValidationException when the date is not in the past.")]
  public void Given_FutureDate_When_Deserialize_Then_ValidationException()
  {
    DateTime future = DateTime.UtcNow.AddDays(2);

    ValidationException exception = Assert.Throws<ValidationException>(
      () => JsonSerializer.Deserialize<Birthdate>(JsonSerializer.Serialize(future), _options));

    Assert.NotEmpty(exception.Errors);
  }

  [Fact(DisplayName = "Write: it should serialize Birthdate as an ISO-8601 string.")]
  public void Given_Birthdate_When_Serialize_Then_Iso8601String()
  {
    Birthdate source = new(new DateTime(2001, 1, 2, 3, 4, 5, DateTimeKind.Utc));

    string json = JsonSerializer.Serialize(source, _options);

    Assert.StartsWith("\"", json);
    Assert.Contains("2001-01-02", json);
    Assert.Contains("Z", json, StringComparison.Ordinal);
  }

  [Fact(DisplayName = "Read: it should treat a birthdate without offset as UTC.")]
  public void Given_BirthdateWithoutOffset_When_Deserialize_Then_Utc()
  {
    Birthdate? destination = JsonSerializer.Deserialize<Birthdate>("\"1990-05-17T00:00:00\"", _options);

    Assert.NotNull(destination);
    Assert.Equal(new DateTime(1990, 5, 17, 0, 0, 0, DateTimeKind.Utc), destination.Value);
    Assert.Equal(DateTimeKind.Utc, destination.Value.Kind);
  }
}
