using System.Text.RegularExpressions;
using Krakenar.Infrastructure.Converters;
using Logitar;

namespace Krakenar.Infrastructure.Converters;

[Trait(Traits.Category, Categories.Unit)]
public class DateTimeConverterTests
{
  private static readonly Regex UtcDateTime = new(
    @"\d{4}-\d{2}-\d{2}T\d{2}:\d{2}:\d{2}(?:\.\d+)?Z",
    RegexOptions.CultureInvariant | RegexOptions.Compiled);

  private readonly JsonSerializerOptions _options = new()
  {
    PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    Converters = { new DateTimeConverter() }
  };

  [Theory(DisplayName = "Read/Write: it should convert DateTime values to UTC and serialize them with a Z suffix.")]
  [InlineData(DateTimeKind.Utc)]
  [InlineData(DateTimeKind.Local)]
  [InlineData(DateTimeKind.Unspecified)]
  public void Given_DateTimeKind_When_SerializeThenDeserialize_Then_UtcWithZ(DateTimeKind kind)
  {
    DateTime source = DateTime.SpecifyKind(new DateTime(2026, 6, 15, 12, 0, 0), kind);
    Sample payload = new() { CreatedOn = source, ExpiresOn = source };

    string json = JsonSerializer.Serialize(payload, _options);
    Sample? destination = JsonSerializer.Deserialize<Sample>(json, _options);

    Assert.Equal(2, UtcDateTime.Count(json));
    Assert.DoesNotContain("+", json, StringComparison.Ordinal);
    Assert.NotNull(destination);
    Assert.Equal(source.AsUniversalTime(), destination.CreatedOn);
    Assert.Equal(DateTimeKind.Utc, destination.CreatedOn.Kind);
    Assert.Equal(source.AsUniversalTime(), destination.ExpiresOn);
    Assert.Equal(DateTimeKind.Utc, destination.ExpiresOn?.Kind);
  }

  [Fact(DisplayName = "Read: it should treat a DateTime without offset as UTC.")]
  public void Given_DateTimeWithoutOffset_When_Deserialize_Then_Utc()
  {
    Sample? destination = JsonSerializer.Deserialize<Sample>("""{"createdOn":"2026-06-15T12:00:00","expiresOn":"2026-06-15T12:00:00"}""", _options);

    Assert.NotNull(destination);
    Assert.Equal(new DateTime(2026, 6, 15, 12, 0, 0, DateTimeKind.Utc), destination.CreatedOn);
    Assert.Equal(DateTimeKind.Utc, destination.CreatedOn.Kind);
    Assert.Equal(new DateTime(2026, 6, 15, 12, 0, 0, DateTimeKind.Utc), destination.ExpiresOn);
  }

  private sealed class Sample
  {
    public DateTime CreatedOn { get; set; }
    public DateTime? ExpiresOn { get; set; }
  }
}
