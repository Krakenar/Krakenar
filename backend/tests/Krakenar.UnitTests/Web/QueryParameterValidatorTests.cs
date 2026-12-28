using FluentValidation;
using FluentValidation.Results;
using Krakenar.Core;
using Krakenar.Core.Localization;
using Krakenar.Core.Realms;

namespace Krakenar.Web;

[Trait(Traits.Category, Categories.Unit)]
public class QueryParameterValidatorTests
{
  private const string GuidD = "00000000-0000-0000-0000-000000000001";

  [Theory(DisplayName = "ValidateCustomIdentifierValue: it should accept a non-empty value within the maximum length.")]
  [InlineData("12345")]
  [InlineData("  12345  ")]
  public void Given_ValidValue_When_ValidateCustomIdentifierValue_Then_Accepted(string customIdentifierValue)
  {
    QueryParameterValidator.ValidateCustomIdentifierValue(customIdentifierValue);
  }

  [Fact(DisplayName = "ValidateCustomIdentifierValue: it should accept a value at the maximum length.")]
  public void Given_ValueAtMaximumLength_When_ValidateCustomIdentifierValue_Then_Accepted()
  {
    string customIdentifierValue = new('a', CustomIdentifierValue.MaximumLength);
    QueryParameterValidator.ValidateCustomIdentifierValue(customIdentifierValue);
  }

  [Theory(DisplayName = "ValidateCustomIdentifierValue: it should reject a missing or blank value.")]
  [InlineData(null)]
  [InlineData("")]
  [InlineData("   ")]
  public void Given_MissingOrBlankValue_When_ValidateCustomIdentifierValue_Then_ValidationException(string? customIdentifierValue)
  {
    AssertInvalid(() => QueryParameterValidator.ValidateCustomIdentifierValue(customIdentifierValue), "customIdentifierValue", customIdentifierValue ?? string.Empty);
  }

  [Fact(DisplayName = "ValidateCustomIdentifierValue: it should reject a value over the maximum length.")]
  public void Given_ValueOverMaximumLength_When_ValidateCustomIdentifierValue_Then_ValidationException()
  {
    string customIdentifierValue = new('a', CustomIdentifierValue.MaximumLength + 1);
    AssertInvalid(() => QueryParameterValidator.ValidateCustomIdentifierValue(customIdentifierValue), "customIdentifierValue", customIdentifierValue);
  }

  [Theory(DisplayName = "ValidateIdOrLocale: it should accept a GUID or a valid locale.")]
  [InlineData(GuidD)]
  [InlineData("  " + GuidD + "  ")]
  [InlineData("fr")]
  [InlineData("fr-CA")]
  public void Given_ValidIdOrLocale_When_ValidateIdOrLocale_Then_Accepted(string language)
  {
    QueryParameterValidator.ValidateIdOrLocale(language);
  }

  [Theory(DisplayName = "ValidateIdOrLocale: it should reject a missing, blank, or invalid value.")]
  [InlineData(null)]
  [InlineData("")]
  [InlineData("   ")]
  [InlineData("not-a-locale")]
  public void Given_InvalidIdOrLocale_When_ValidateIdOrLocale_Then_ValidationException(string? language)
  {
    AssertInvalid(() => QueryParameterValidator.ValidateIdOrLocale(language), "language", language ?? string.Empty);
  }

  [Fact(DisplayName = "ValidateIdOrLocale: it should reject a locale over the maximum length.")]
  public void Given_LocaleOverMaximumLength_When_ValidateIdOrLocale_Then_ValidationException()
  {
    string language = new('a', Locale.MaximumLength + 1);
    AssertInvalid(() => QueryParameterValidator.ValidateIdOrLocale(language), "language", language);
  }

  [Theory(DisplayName = "ValidateIdOrUniqueName: it should accept a GUID or a unique name.")]
  [InlineData(GuidD)]
  [InlineData("  " + GuidD + "  ")]
  [InlineData("admin")]
  public void Given_ValidIdOrUniqueName_When_ValidateIdOrUniqueName_Then_Accepted(string role)
  {
    QueryParameterValidator.ValidateIdOrUniqueName(role);
  }

  [Fact(DisplayName = "ValidateIdOrUniqueName: it should accept a unique name at the maximum length.")]
  public void Given_UniqueNameAtMaximumLength_When_ValidateIdOrUniqueName_Then_Accepted()
  {
    string role = new('a', UniqueName.MaximumLength);
    QueryParameterValidator.ValidateIdOrUniqueName(role);
  }

  [Theory(DisplayName = "ValidateIdOrUniqueName: it should reject a missing or blank value.")]
  [InlineData(null)]
  [InlineData("")]
  [InlineData("   ")]
  public void Given_MissingOrBlankValue_When_ValidateIdOrUniqueName_Then_ValidationException(string? role)
  {
    AssertInvalid(() => QueryParameterValidator.ValidateIdOrUniqueName(role), "role", role ?? string.Empty);
  }

  [Fact(DisplayName = "ValidateIdOrUniqueName: it should reject a value over the unique name maximum length.")]
  public void Given_ValueOverMaximumLength_When_ValidateIdOrUniqueName_Then_ValidationException()
  {
    string role = new('a', UniqueName.MaximumLength + 1);
    AssertInvalid(() => QueryParameterValidator.ValidateIdOrUniqueName(role), "role", role);
  }

  [Theory(DisplayName = "ValidateIdentifier: it should accept a valid identifier.")]
  [InlineData("Google")]
  [InlineData("content_type")]
  public void Given_ValidIdentifier_When_ValidateIdentifier_Then_Accepted(string key)
  {
    QueryParameterValidator.ValidateIdentifier(key);
  }

  [Fact(DisplayName = "ValidateIdentifier: it should accept an identifier at the maximum length.")]
  public void Given_IdentifierAtMaximumLength_When_ValidateIdentifier_Then_Accepted()
  {
    string key = new('a', Identifier.MaximumLength);
    QueryParameterValidator.ValidateIdentifier(key);
  }

  [Theory(DisplayName = "ValidateIdentifier: it should reject a missing, blank, or invalid identifier.")]
  [InlineData(null)]
  [InlineData("")]
  [InlineData("   ")]
  [InlineData("1abc")]
  [InlineData("hello-world")]
  public void Given_InvalidIdentifier_When_ValidateIdentifier_Then_ValidationException(string? key)
  {
    AssertInvalid(() => QueryParameterValidator.ValidateIdentifier(key), "key", key ?? string.Empty);
  }

  [Fact(DisplayName = "ValidateIdentifier: it should reject an identifier over the maximum length.")]
  public void Given_IdentifierOverMaximumLength_When_ValidateIdentifier_Then_ValidationException()
  {
    string key = new('a', Identifier.MaximumLength + 1);
    AssertInvalid(() => QueryParameterValidator.ValidateIdentifier(key), "key", key);
  }

  [Theory(DisplayName = "ValidateLocale: it should accept a valid locale.")]
  [InlineData("fr")]
  [InlineData("fr-CA")]
  [InlineData("en-US")]
  public void Given_ValidLocale_When_ValidateLocale_Then_Accepted(string locale)
  {
    QueryParameterValidator.ValidateLocale(locale);
  }

  [Theory(DisplayName = "ValidateLocale: it should reject a missing, blank, GUID, or invalid locale.")]
  [InlineData(null)]
  [InlineData("")]
  [InlineData("   ")]
  [InlineData(GuidD)]
  [InlineData("not-a-locale")]
  public void Given_InvalidLocale_When_ValidateLocale_Then_ValidationException(string? locale)
  {
    AssertInvalid(() => QueryParameterValidator.ValidateLocale(locale), "locale", locale ?? string.Empty);
  }

  [Fact(DisplayName = "ValidateLocale: it should reject a locale over the maximum length.")]
  public void Given_LocaleOverMaximumLength_When_ValidateLocale_Then_ValidationException()
  {
    string locale = new('a', Locale.MaximumLength + 1);
    AssertInvalid(() => QueryParameterValidator.ValidateLocale(locale), "locale", locale);
  }

  [Theory(DisplayName = "ValidateSlug: it should accept a valid slug.")]
  [InlineData("e2e-tests")]
  [InlineData("Hello-World")]
  public void Given_ValidSlug_When_ValidateSlug_Then_Accepted(string uniqueSlug)
  {
    QueryParameterValidator.ValidateSlug(uniqueSlug);
  }

  [Fact(DisplayName = "ValidateSlug: it should accept a slug at the maximum length.")]
  public void Given_SlugAtMaximumLength_When_ValidateSlug_Then_Accepted()
  {
    string uniqueSlug = new('a', Slug.MaximumLength);
    QueryParameterValidator.ValidateSlug(uniqueSlug);
  }

  [Theory(DisplayName = "ValidateSlug: it should reject a missing, blank, or invalid slug.")]
  [InlineData(null)]
  [InlineData("")]
  [InlineData("   ")]
  [InlineData("hello_world")]
  [InlineData("-test")]
  public void Given_InvalidSlug_When_ValidateSlug_Then_ValidationException(string? uniqueSlug)
  {
    AssertInvalid(() => QueryParameterValidator.ValidateSlug(uniqueSlug), "uniqueSlug", uniqueSlug ?? string.Empty);
  }

  [Fact(DisplayName = "ValidateSlug: it should reject a slug over the maximum length.")]
  public void Given_SlugOverMaximumLength_When_ValidateSlug_Then_ValidationException()
  {
    string uniqueSlug = new('a', Slug.MaximumLength + 1);
    AssertInvalid(() => QueryParameterValidator.ValidateSlug(uniqueSlug), "uniqueSlug", uniqueSlug);
  }

  [Theory(DisplayName = "ValidateUniqueName: it should accept a non-empty unique name.")]
  [InlineData("admin")]
  [InlineData("role_name")]
  public void Given_ValidUniqueName_When_ValidateUniqueName_Then_Accepted(string uniqueName)
  {
    QueryParameterValidator.ValidateUniqueName(uniqueName);
  }

  [Fact(DisplayName = "ValidateUniqueName: it should accept a unique name at the maximum length.")]
  public void Given_UniqueNameAtMaximumLength_When_ValidateUniqueName_Then_Accepted()
  {
    string uniqueName = new('a', UniqueName.MaximumLength);
    QueryParameterValidator.ValidateUniqueName(uniqueName);
  }

  [Theory(DisplayName = "ValidateUniqueName: it should reject a missing or blank unique name.")]
  [InlineData(null)]
  [InlineData("")]
  [InlineData("   ")]
  public void Given_MissingOrBlankUniqueName_When_ValidateUniqueName_Then_ValidationException(string? uniqueName)
  {
    AssertInvalid(() => QueryParameterValidator.ValidateUniqueName(uniqueName), "uniqueName", uniqueName ?? string.Empty);
  }

  [Fact(DisplayName = "ValidateUniqueName: it should reject a unique name over the maximum length.")]
  public void Given_UniqueNameOverMaximumLength_When_ValidateUniqueName_Then_ValidationException()
  {
    string uniqueName = new('a', UniqueName.MaximumLength + 1);
    AssertInvalid(() => QueryParameterValidator.ValidateUniqueName(uniqueName), "uniqueName", uniqueName);
  }

  [Theory(DisplayName = "ValidateUniqueNameOrEmailAddress: it should accept a unique name or an email address.")]
  [InlineData("admin")]
  [InlineData("user@example.com")]
  public void Given_ValidUniqueNameOrEmail_When_ValidateUniqueNameOrEmailAddress_Then_Accepted(string uniqueName)
  {
    QueryParameterValidator.ValidateUniqueNameOrEmailAddress(uniqueName);
  }

  [Theory(DisplayName = "ValidateUniqueNameOrEmailAddress: it should reject a missing or blank value.")]
  [InlineData(null)]
  [InlineData("")]
  [InlineData("   ")]
  public void Given_MissingOrBlankValue_When_ValidateUniqueNameOrEmailAddress_Then_ValidationException(string? uniqueName)
  {
    AssertInvalid(() => QueryParameterValidator.ValidateUniqueNameOrEmailAddress(uniqueName), "uniqueName", uniqueName ?? string.Empty);
  }

  [Fact(DisplayName = "ValidateUniqueNameOrEmailAddress: it should reject a value over the maximum length.")]
  public void Given_ValueOverMaximumLength_When_ValidateUniqueNameOrEmailAddress_Then_ValidationException()
  {
    string uniqueName = new('a', UniqueName.MaximumLength + 1);
    AssertInvalid(() => QueryParameterValidator.ValidateUniqueNameOrEmailAddress(uniqueName), "uniqueName", uniqueName);
  }

  private static void AssertInvalid(Action action, string propertyName, object? attemptedValue)
  {
    ValidationException exception = Assert.Throws<ValidationException>(action);
    ValidationFailure failure = Assert.Single(exception.Errors);
    Assert.Equal(propertyName, failure.PropertyName);
    Assert.Equal(attemptedValue, failure.AttemptedValue);
  }
}
