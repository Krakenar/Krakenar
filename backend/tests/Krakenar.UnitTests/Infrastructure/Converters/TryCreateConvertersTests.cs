using System.Text.Json.Serialization;
using FluentValidation;
using Krakenar.Core;
using Krakenar.Core.Localization;
using Krakenar.Core.Messages;
using Krakenar.Core.Realms;
using Krakenar.Core.Templates;
using Krakenar.Core.Tokens;
using Krakenar.Core.Users;
using Krakenar.Infrastructure.Converters;
using TimeZone = Krakenar.Core.Localization.TimeZone;

namespace Krakenar.Infrastructure.Converters;

[Trait(Traits.Category, Categories.Unit)]
public class TryCreateConvertersTests
{
  [Fact(DisplayName = "DisplayNameConverter: it should round-trip and map blank values to null.")]
  public void Given_DisplayName_When_Convert_Then_RoundTripAndNullForBlank()
  {
    JsonSerializerOptions options = Options(new DisplayNameConverter());
    DisplayName source = new("Krakenar");

    Assert.Equal(source, JsonSerializer.Deserialize<DisplayName>(JsonSerializer.Serialize(source, options), options));
    Assert.Null(JsonSerializer.Deserialize<DisplayName>("\"\"", options));
    Assert.Null(JsonSerializer.Deserialize<DisplayName>("\"   \"", options));
  }

  [Fact(DisplayName = "DescriptionConverter: it should round-trip and map blank values to null.")]
  public void Given_Description_When_Convert_Then_RoundTripAndNullForBlank()
  {
    JsonSerializerOptions options = Options(new DescriptionConverter());
    Description source = new("A long description.");

    Assert.Equal(source, JsonSerializer.Deserialize<Description>(JsonSerializer.Serialize(source, options), options));
    Assert.Null(JsonSerializer.Deserialize<Description>("null", options));
  }

  [Fact(DisplayName = "UrlConverter: it should round-trip a valid URL and return null for blank.")]
  public void Given_Url_When_Convert_Then_RoundTripAndNullForBlank()
  {
    JsonSerializerOptions options = Options(new UrlConverter());
    Url source = new("https://example.com/path");

    Url? destination = JsonSerializer.Deserialize<Url>(JsonSerializer.Serialize(source, options), options);

    Assert.Equal(source.Value, destination?.Value);
    Assert.Null(JsonSerializer.Deserialize<Url>("\"   \"", options));
  }

  [Fact(DisplayName = "UrlConverter: it should throw ValidationException for an invalid URL.")]
  public void Given_InvalidUrl_When_Deserialize_Then_ValidationException()
  {
    JsonSerializerOptions options = Options(new UrlConverter());

    Assert.Throws<ValidationException>(() => JsonSerializer.Deserialize<Url>("\"not a url\"", options));
  }

  [Fact(DisplayName = "LocaleConverter: it should round-trip a locale code.")]
  public void Given_Locale_When_Convert_Then_RoundTrip()
  {
    JsonSerializerOptions options = Options(new LocaleConverter());
    Locale source = new("fr-CA");

    Locale? destination = JsonSerializer.Deserialize<Locale>(JsonSerializer.Serialize(source, options), options);

    Assert.Equal("fr-CA", destination?.Code);
    Assert.Null(JsonSerializer.Deserialize<Locale>("\"\"", options));
  }

  [Fact(DisplayName = "TimeZoneConverter: it should write the IANA id and round-trip.")]
  public void Given_TimeZone_When_Convert_Then_WritesIdAndRoundTrips()
  {
    JsonSerializerOptions options = Options(new TimeZoneConverter());
    TimeZone source = new("America/Toronto");

    string json = JsonSerializer.Serialize(source, options);
    TimeZone? destination = JsonSerializer.Deserialize<TimeZone>(json, options);

    Assert.Equal("\"America/Toronto\"", json);
    Assert.Equal(source.Id, destination?.Id);
  }

  [Fact(DisplayName = "GenderConverter / PersonNameConverter: they should round-trip scalar values.")]
  public void Given_GenderAndPersonName_When_Convert_Then_RoundTrip()
  {
    JsonSerializerOptions genderOptions = Options(new GenderConverter());
    JsonSerializerOptions personOptions = Options(new PersonNameConverter());

    Gender gender = new("female");
    PersonName personName = new("Ada");

    Assert.Equal(gender, JsonSerializer.Deserialize<Gender>(JsonSerializer.Serialize(gender, genderOptions), genderOptions));
    Assert.Equal(personName, JsonSerializer.Deserialize<PersonName>(JsonSerializer.Serialize(personName, personOptions), personOptions));
  }

  [Fact(DisplayName = "SlugConverter: it should round-trip and reject invalid slugs.")]
  public void Given_Slug_When_Convert_Then_RoundTripOrValidationException()
  {
    JsonSerializerOptions options = Options(new SlugConverter());
    Slug source = new("my-realm");

    Assert.Equal(source, JsonSerializer.Deserialize<Slug>(JsonSerializer.Serialize(source, options), options));
    Assert.Throws<ValidationException>(() => JsonSerializer.Deserialize<Slug>("\"Invalid Slug\"", options));
  }

  [Fact(DisplayName = "TemplateSubjectConverter: it should round-trip and map blank values to null.")]
  public void Given_TemplateSubject_When_Convert_Then_RoundTripAndNullForBlank()
  {
    JsonSerializerOptions options = Options(new TemplateSubjectConverter());
    TemplateSubject source = new("Welcome {{user}}");

    Assert.Equal(source, JsonSerializer.Deserialize<TemplateSubject>(JsonSerializer.Serialize(source, options), options));
    Assert.Null(JsonSerializer.Deserialize<TemplateSubject>("\"   \"", options));
  }

  [Fact(DisplayName = "SigningKeyConverter: it should round-trip a valid key and reject short keys.")]
  public void Given_SigningKey_When_Convert_Then_RoundTripOrValidationException()
  {
    JsonSerializerOptions options = Options(new SigningKeyConverter());
    SigningKey source = new(new string('k', SigningKey.MinimumLength));

    Assert.Equal(source, JsonSerializer.Deserialize<SigningKey>(JsonSerializer.Serialize(source, options), options));
    Assert.Null(JsonSerializer.Deserialize<SigningKey>("\"\"", options));
    Assert.Throws<ValidationException>(() => JsonSerializer.Deserialize<SigningKey>("\"too-short\"", options));
  }

  [Fact(DisplayName = "CustomAttributeValueConverter / CustomIdentifierValueConverter / VariableValueConverter / TranslationValueConverter: they should round-trip.")]
  public void Given_ScalarValueObjects_When_Convert_Then_RoundTrip()
  {
    AssertRoundTrip(new CustomAttributeValueConverter(), new CustomAttributeValue("Engineering"));
    AssertRoundTrip(new CustomIdentifierValueConverter(), new CustomIdentifierValue("ext-42"));
    AssertRoundTrip(new VariableValueConverter(), new VariableValue("hello"));
    AssertRoundTrip(new TranslationValueConverter(), new TranslationValue("Bonjour"));
  }

  private static void AssertRoundTrip<T>(JsonConverter<T> converter, T source)
  {
    JsonSerializerOptions options = Options(converter);
    T? destination = JsonSerializer.Deserialize<T>(JsonSerializer.Serialize(source, options), options);
    Assert.Equal(source, destination);
  }

  private static JsonSerializerOptions Options(JsonConverter converter) => new()
  {
    Converters = { converter }
  };
}
